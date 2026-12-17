using MicroMob.API.Extensions;
using MicroMob.Core.Models;
using MicroMob.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MicroMob.API.Controllers;

[ApiController]
[Route("api/v1/spaces")]
[Authorize]
public class SpaceController : ControllerBase
{
    private readonly CreateSpaceService _createSpaceService;
    private readonly GetAllSpacesService _getAllSpacesService;
    private readonly GetSpaceService _getSpaceService;
    private readonly UpdateSpaceService _updateSpaceService;
    private readonly OccupySpaceService _occupySpaceService;
    private readonly ReleaseSpaceService _releaseSpaceService;
    private readonly DeleteSpaceService _deleteSpaceService;

    public SpaceController(
        CreateSpaceService createSpaceService,
        GetAllSpacesService getAllSpacesService,
        GetSpaceService getSpaceService,
        UpdateSpaceService updateSpaceService,
        OccupySpaceService occupySpaceService,
        ReleaseSpaceService releaseSpaceService,
        DeleteSpaceService deleteSpaceService)
    {
        _createSpaceService = createSpaceService;
        _getAllSpacesService = getAllSpacesService;
        _getSpaceService = getSpaceService;
        _updateSpaceService = updateSpaceService;
        _occupySpaceService = occupySpaceService;
        _releaseSpaceService = releaseSpaceService;
        _deleteSpaceService = deleteSpaceService;
    }

    [HttpPost]
    [Authorize(Roles = "Operator,Admin")]
    [ProducesResponseType(typeof(SpaceResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateSpaceRequest request)
    {
        var (requesterId, requesterRole) = User.GetRequiredUserContext();
        var response = await _createSpaceService.ExecuteAsync(request, requesterId, requesterRole);

        return CreatedAtAction(nameof(GetSpaceById), new { id = response.Id }, response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PaginationResponse<SpaceResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllSpaces(
        [FromQuery] PaginationRequest pagination,
        [FromQuery] long? stationId = null,
        CancellationToken ct = default)
    {
        var response = await _getAllSpacesService.ExecuteAsync(pagination, stationId, ct);
        return Ok(response);
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(SpaceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSpaceById(long id, CancellationToken ct)
    {
        var response = await _getSpaceService.ExecuteAsync(id, ct);
        return Ok(response);
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = "Operator,Admin")]
    [ProducesResponseType(typeof(SpaceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateSpaceRequest request)
    {
        var (requesterId, requesterRole) = User.GetRequiredUserContext();
        var response = await _updateSpaceService.ExecuteAsync(id, request, requesterId, requesterRole);
        return Ok(response);
    }

    [HttpPatch("{id:long}/occupy")]
    [Authorize(Roles = "Customer,Operator,Admin")]
    [ProducesResponseType(typeof(SpaceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Occupy(long id, [FromBody] OccupySpaceRequest request)
    {
        var (requesterId, requesterRole) = User.GetRequiredUserContext();
        var response = await _occupySpaceService.ExecuteAsync(id, request, requesterId, requesterRole);
        return Ok(response);
    }

    [HttpPatch("{id:long}/release")]
    [Authorize(Roles = "Customer,Operator,Admin")]
    [ProducesResponseType(typeof(SpaceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Release(long id)
    {
        var (requesterId, requesterRole) = User.GetRequiredUserContext();
        var response = await _releaseSpaceService.ExecuteAsync(id, requesterId, requesterRole);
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
        await _deleteSpaceService.ExecuteAsync(id, requesterId, requesterRole);
        return NoContent();
    }
}
