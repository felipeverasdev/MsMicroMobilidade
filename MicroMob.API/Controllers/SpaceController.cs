using MicroMob.API.Filters;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Models;
using MicroMob.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace MicroMob.API.Controllers;

[ApiController]
[Route("api/v1/spaces")]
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
    [RequireUserRole(UserRole.Operator, UserRole.Admin)]
    [ProducesResponseType(typeof(SpaceResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateSpaceRequest request)
    {
        var response = await _createSpaceService.ExecuteAsync(request);

        return CreatedAtAction(nameof(GetSpaceById), new { id = response.Id }, response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<SpaceResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllSpaces([FromQuery] long? stationId = null)
    {
        var response = await _getAllSpacesService.ExecuteAsync(stationId);
        return Ok(response);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(SpaceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSpaceById(Guid id)
    {
        var response = await _getSpaceService.ExecuteAsync(id);
        return Ok(response);
    }

    [HttpPut("{id:guid}")]
    [RequireUserRole(UserRole.Operator, UserRole.Admin)]
    [ProducesResponseType(typeof(SpaceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateSpaceRequest request)
    {
        var response = await _updateSpaceService.ExecuteAsync(id, request);
        return Ok(response);
    }

    [HttpPatch("{id:guid}/occupy")]
    [RequireUserRole(UserRole.Customer, UserRole.Operator, UserRole.Admin)]
    [ProducesResponseType(typeof(SpaceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Occupy(Guid id, [FromBody] OccupySpaceRequest request)
    {
        var response = await _occupySpaceService.ExecuteAsync(id, request);
        return Ok(response);
    }

    [HttpPatch("{id:guid}/release")]
    [RequireUserRole(UserRole.Customer, UserRole.Operator, UserRole.Admin)]
    [ProducesResponseType(typeof(SpaceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Release(Guid id)
    {
        var response = await _releaseSpaceService.ExecuteAsync(id);
        return Ok(response);
    }

    [HttpDelete("{id:guid}")]
    [RequireUserRole(UserRole.Operator, UserRole.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _deleteSpaceService.ExecuteAsync(id);
        return NoContent();
    }
}
