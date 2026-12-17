using MicroMob.API.Extensions;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Models;
using MicroMob.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MicroMob.API.Controllers;

[ApiController]
[Route("api/v1/stations")]
[Authorize]
public class StationController : ControllerBase
{
    private readonly CreateStationService _createStationService;
    private readonly GetAllStationsService _getAllStationsService;
    private readonly GetStationService _getStationService;
    private readonly UpdateStationService _updateStationService;
    private readonly ChangeStationStatusService _changeStationStatusService;
    private readonly DeleteStationService _deleteStationService;
    private readonly GetAllSpacesService _getAllSpacesService;

    public StationController(
        CreateStationService createStationService,
        GetAllStationsService getAllStationsService,
        GetStationService getStationService,
        UpdateStationService updateStationService,
        ChangeStationStatusService changeStationStatusService,
        DeleteStationService deleteStationService,
        GetAllSpacesService getAllSpacesService)
    {
        _createStationService = createStationService;
        _getAllStationsService = getAllStationsService;
        _getStationService = getStationService;
        _updateStationService = updateStationService;
        _changeStationStatusService = changeStationStatusService;
        _deleteStationService = deleteStationService;
        _getAllSpacesService = getAllSpacesService;
    }

    [HttpPost]
    [Authorize(Roles = "Operator,Admin")]
    [ProducesResponseType(typeof(StationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateStationRequest request)
    {
        var (requesterId, requesterRole) = User.GetRequiredUserContext();
        var response = await _createStationService.ExecuteAsync(request, requesterId, requesterRole);

        return CreatedAtAction(nameof(GetStationById), new { id = response.Id }, response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PaginationResponse<StationResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllStations([FromQuery] PaginationRequest pagination, CancellationToken ct)
    {
        var (_, requesterRole) = User.GetRequiredUserContext();
        var response = await _getAllStationsService.ExecuteAsync(pagination, ct);

        if (requesterRole == UserRole.Customer)
        {
            var sanitized = response.Items.Select(s => s with { OperatorName = null }).ToList();
            return Ok(new PaginationResponse<StationResponse>(sanitized, response.Page, response.PageSize, response.TotalCount));
        }

        return Ok(response);
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(StationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStationById(long id, CancellationToken ct)
    {
        var (_, requesterRole) = User.GetRequiredUserContext();
        var response = await _getStationService.ExecuteAsync(id, ct);

        if (requesterRole == UserRole.Customer)
            response = response with { OperatorName = null };

        return Ok(response);
    }

    [HttpGet("{id:long}/spaces")]
    [ProducesResponseType(typeof(PaginationResponse<SpaceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSpacesByStation(long id, [FromQuery] PaginationRequest pagination, CancellationToken ct)
    {
        await _getStationService.ExecuteAsync(id, ct);

        var spaces = await _getAllSpacesService.ExecuteAsync(pagination, id, ct);
        return Ok(spaces);
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = "Operator,Admin")]
    [ProducesResponseType(typeof(StationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateStationRequest request)
    {
        var (requesterId, requesterRole) = User.GetRequiredUserContext();
        var response = await _updateStationService.ExecuteAsync(id, request, requesterId, requesterRole);
        return Ok(response);
    }

    [HttpPatch("{id:long}/status")]
    [Authorize(Roles = "Operator,Admin")]
    [ProducesResponseType(typeof(StationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeStatus(long id, [FromBody] UpdateStationStatusRequest request)
    {
        var (requesterId, requesterRole) = User.GetRequiredUserContext();
        var response = await _changeStationStatusService.ExecuteAsync(id, request, requesterId, requesterRole);
        return Ok(response);
    }

    [HttpDelete("{id:long}")]
    [Authorize(Roles = "Operator,Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id)
    {
        var (requesterId, requesterRole) = User.GetRequiredUserContext();
        await _deleteStationService.ExecuteAsync(id, requesterId, requesterRole);
        return NoContent();
    }
}
