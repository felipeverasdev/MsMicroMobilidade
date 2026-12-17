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
    private readonly StationService _stationService;
    private readonly SpaceService _spaceService;

    public StationController(StationService stationService, SpaceService spaceService)
    {
        _stationService = stationService;
        _spaceService = spaceService;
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
        var response = await _stationService.CreateAsync(request, requesterId, requesterRole);

        return CreatedAtAction(nameof(GetStationById), new { id = response.Id }, response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PaginationResponse<StationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAllStations([FromQuery] PaginationRequest pagination, [FromQuery] StationStatus? status = null,
        [FromQuery] string? search = null, [FromQuery] bool? hasAvailableSpaces = null, [FromQuery] bool? hasOccupiedSpaces = null,
        CancellationToken ct = default)
    {
        var (_, requesterRole) = User.GetRequiredUserContext();
        var response = await _stationService.GetAllAsync(pagination, status, search, hasAvailableSpaces, hasOccupiedSpaces, ct);

        if (requesterRole == UserRole.Customer)
        {
            var sanitized = response.Items.Select(s => s with { OperatorName = null }).ToList();
            return Ok(new PaginationResponse<StationResponse>(sanitized, response.Page, response.PageSize, response.TotalCount));
        }

        return Ok(response);
    }

    [HttpGet("export")]
    [Authorize(Roles = "Operator,Admin")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ExportCsv([FromQuery] PaginationRequest pagination, [FromQuery] bool exportAll = false,
        [FromQuery] StationStatus? status = null, [FromQuery] string? search = null, [FromQuery] bool? hasAvailableSpaces = null,
        [FromQuery] bool? hasOccupiedSpaces = null, CancellationToken ct = default)
    {
        var bytes = await _stationService.ExportCsvAsync(pagination, exportAll, status, search, hasAvailableSpaces, hasOccupiedSpaces, ct);
        return File(bytes, "text/csv; charset=utf-8", "estacoes.csv");
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(StationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStationById(long id, CancellationToken ct)
    {
        var (_, requesterRole) = User.GetRequiredUserContext();
        var response = await _stationService.GetByIdAsync(id, ct);

        if (requesterRole == UserRole.Customer)
            response = response with { OperatorName = null };

        return Ok(response);
    }

    [HttpGet("{id:long}/spaces")]
    [ProducesResponseType(typeof(PaginationResponse<SpaceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSpacesByStation(long id, [FromQuery] PaginationRequest pagination, CancellationToken ct)
    {
        await _stationService.GetByIdAsync(id, ct);

        var spaces = await _spaceService.GetAllAsync(pagination, id, ct: ct);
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
        var response = await _stationService.UpdateAsync(id, request, requesterId, requesterRole);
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
        var response = await _stationService.ChangeStatusAsync(id, request, requesterId, requesterRole);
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
        await _stationService.DeleteAsync(id, requesterId, requesterRole);
        return NoContent();
    }
}
