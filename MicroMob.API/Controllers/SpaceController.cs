using MicroMob.API.Extensions;
using MicroMob.Core.Domain.Enums;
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
    private readonly SpaceService _spaceService;

    public SpaceController(SpaceService spaceService)
    {
        _spaceService = spaceService;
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
        var response = await _spaceService.CreateAsync(request, requesterId, requesterRole);

        return CreatedAtAction(nameof(GetSpaceById), new { id = response.Id }, response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PaginationResponse<SpaceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAllSpaces([FromQuery] PaginationRequest pagination, [FromQuery] long? stationId = null,
        [FromQuery] SpaceType? spaceType = null, [FromQuery] bool? isOccupied = null, [FromQuery] string? search = null, CancellationToken ct = default)
    {
        var response = await _spaceService.GetAllAsync(pagination, stationId, spaceType, isOccupied, search, ct);
        return Ok(response);
    }

    [HttpGet("export")]
    [Authorize(Roles = "Operator,Admin")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ExportCsv([FromQuery] PaginationRequest pagination, [FromQuery] bool exportAll = false,
        [FromQuery] long? stationId = null, [FromQuery] SpaceType? spaceType = null, [FromQuery] bool? isOccupied = null,
        [FromQuery] string? search = null, CancellationToken ct = default)
    {
        var bytes = await _spaceService.ExportCsvAsync(pagination, exportAll, stationId, spaceType, isOccupied, search, ct);
        return File(bytes, "text/csv; charset=utf-8", "vagas.csv");
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(SpaceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSpaceById(long id, CancellationToken ct)
    {
        var response = await _spaceService.GetByIdAsync(id, ct);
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
        var response = await _spaceService.UpdateAsync(id, request, requesterId, requesterRole);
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
        var response = await _spaceService.OccupyAsync(id, request, requesterId, requesterRole);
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
        var response = await _spaceService.ReleaseAsync(id, requesterId, requesterRole);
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
        await _spaceService.DeleteAsync(id, requesterId, requesterRole);
        return NoContent();
    }
}
