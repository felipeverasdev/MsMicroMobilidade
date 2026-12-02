using MicroMob.Core.Models;
using MicroMob.Core.Services;
using Microsoft.AspNetCore.Mvc;

namespace MicroMob.API.Controllers;

[ApiController]
[Route("api/v1/stations")]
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
    [ProducesResponseType(typeof(StationResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateStationRequest request)
    {
        var response = await _createStationService.ExecuteAsync(request);

        return CreatedAtAction(nameof(GetStationById), new { id = response.Id }, response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<StationResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllStations()
    {
        var response = await _getAllStationsService.ExecuteAsync();
        return Ok(response);
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(StationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetStationById(long id)
    {
        var response = await _getStationService.ExecuteAsync(id);

        if (response is null)
            return NotFound(new { error = $"Estação com ID '{id}' não encontrada." });

        return Ok(response);
    }

    [HttpGet("{id:long}/spaces")]
    [ProducesResponseType(typeof(IEnumerable<SpaceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSpacesByStation(long id)
    {
        var station = await _getStationService.ExecuteAsync(id);

        if (station is null)
            return NotFound(new { error = $"Estação com ID '{id}' não encontrada." });

        var spaces = await _getAllSpacesService.ExecuteAsync(id);
        return Ok(spaces);
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(StationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateStationRequest request)
    {
        var response = await _updateStationService.ExecuteAsync(id, request);

        if (response is null)
            return NotFound(new { error = $"Estação com ID '{id}' não encontrada." });

        return Ok(response);
    }

    [HttpPatch("{id:long}/status")]
    [ProducesResponseType(typeof(StationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeStatus(long id, [FromBody] UpdateStationStatusRequest request)
    {
        var response = await _changeStationStatusService.ExecuteAsync(id, request);

        if (response is null)
            return NotFound(new { error = $"Estação com ID '{id}' não encontrada." });

        return Ok(response);
    }

    [HttpDelete("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id)
    {
        var deleted = await _deleteStationService.ExecuteAsync(id);

        if (!deleted)
            return NotFound(new { error = $"Estação com ID '{id}' não encontrada." });

        return NoContent();
    }
}
