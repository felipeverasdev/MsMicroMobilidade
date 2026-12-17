using MicroMob.API.Extensions;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MicroMob.API.Controllers;

[ApiController]
[Route("api/v1/vehicles")]
[Authorize]
public class VehicleController : ControllerBase
{
    private readonly CreateVehicleService _createVehicleService;
    private readonly GetAllVehiclesService _getAllVehiclesService;
    private readonly GetVehicleService _getVehicleService;
    private readonly UpdateVehicleService _updateVehicleService;
    private readonly ChangeVehicleStatusService _changeVehicleStatusService;
    private readonly DeleteVehicleService _deleteVehicleService;

    public VehicleController(
        CreateVehicleService createVehicleService,
        GetAllVehiclesService getAllVehiclesService,
        GetVehicleService getVehicleService,
        UpdateVehicleService updateVehicleService,
        ChangeVehicleStatusService changeVehicleStatusService,
        DeleteVehicleService deleteVehicleService)
    {
        _createVehicleService = createVehicleService;
        _getAllVehiclesService = getAllVehiclesService;
        _getVehicleService = getVehicleService;
        _updateVehicleService = updateVehicleService;
        _changeVehicleStatusService = changeVehicleStatusService;
        _deleteVehicleService = deleteVehicleService;
    }

    [HttpPost]
    [Authorize(Roles = "Operator,Admin")]
    [ProducesResponseType(typeof(VehicleResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateVehicleRequest request)
    {
        var response = await _createVehicleService.ExecuteAsync(request);

        return CreatedAtAction(nameof(GetVehicleById), new { id = response.Id }, response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PaginationResponse<VehicleResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAllVehicles(
        [FromQuery] PaginationRequest pagination,
        [FromQuery] VehicleType? category = null,
        [FromQuery] VehicleStatus? status = null,
        [FromQuery] bool? isElectric = null,
        CancellationToken ct = default)
    {
        var (requesterId, requesterRole) = User.GetRequiredUserContext();
        long? customerViewerId = requesterRole == UserRole.Customer ? requesterId : null;

        var response = await _getAllVehiclesService.ExecuteAsync(pagination, category, status, isElectric, customerViewerId, ct);

        if (requesterRole == UserRole.Customer)
        {
            var sanitized = response.Items
                .Select(v => v with { CurrentUserId = v.CurrentUserId == requesterId ? v.CurrentUserId : null })
                .ToList();

            return Ok(new PaginationResponse<VehicleResponse>(sanitized, response.Page, response.PageSize, response.TotalCount));
        }

        return Ok(response);
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(VehicleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetVehicleById(long id, CancellationToken ct)
    {
        var (requesterId, requesterRole) = User.GetRequiredUserContext();
        var response = await _getVehicleService.ExecuteAsync(id, ct);

        if (requesterRole == UserRole.Customer)
        {
            if (response.CurrentSpaceId is null && response.CurrentUserId != requesterId)
                throw new ForbiddenException("Você não tem permissão para visualizar este veículo.");

            response = response with { CurrentUserId = response.CurrentUserId == requesterId ? response.CurrentUserId : null };
        }

        return Ok(response);
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = "Operator,Admin")]
    [ProducesResponseType(typeof(VehicleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateVehicleRequest request)
    {
        var response = await _updateVehicleService.ExecuteAsync(id, request);
        return Ok(response);
    }

    [HttpPatch("{id:long}/status")]
    [Authorize(Roles = "Operator,Admin")]
    [ProducesResponseType(typeof(VehicleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeStatus(long id, [FromBody] UpdateVehicleStatusRequest request)
    {
        var response = await _changeVehicleStatusService.ExecuteAsync(id, request);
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
        await _deleteVehicleService.ExecuteAsync(id);
        return NoContent();
    }
}
