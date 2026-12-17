using MicroMob.API.Extensions;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MicroMob.API.Controllers;

[ApiController]
[Route("api/v1/users")]
public class UserController : ControllerBase
{
    private readonly UserService _userService;

    public UserController(UserService userService)
    {
        _userService = userService;
    }

    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request)
    {
        var requesterRole = User.TryGetUserRole();
        var response = await _userService.CreateAsync(request, requesterRole);

        return CreatedAtAction(nameof(GetUserById), new { id = response.Id }, response);
    }

    [HttpGet]
    [Authorize(Roles = "Operator,Admin")]
    [ProducesResponseType(typeof(PaginationResponse<UserSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAllUsers([FromQuery] PaginationRequest pagination, [FromQuery] UserRole? role = null,
        [FromQuery] UserStatus? status = null, [FromQuery] string? search = null, CancellationToken ct = default)
    {
        var (_, requesterRole) = User.GetRequiredUserContext();
        var response = await _userService.GetAllAsync(pagination, role, status, search, requesterRole, ct);
        return Ok(response);
    }

    [HttpGet("export")]
    [Authorize(Roles = "Operator,Admin")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> ExportCsv([FromQuery] PaginationRequest pagination, [FromQuery] bool exportAll = false,
        [FromQuery] UserRole? role = null, [FromQuery] UserStatus? status = null, [FromQuery] string? search = null, CancellationToken ct = default)
    {
        var (_, requesterRole) = User.GetRequiredUserContext();
        var bytes = await _userService.ExportCsvAsync(pagination, exportAll, role, status, search, requesterRole, ct);
        return File(bytes, "text/csv; charset=utf-8", "usuarios.csv");
    }

    [HttpGet("{id:long}")]
    [Authorize]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserById(long id, CancellationToken ct)
    {
        var (requesterId, requesterRole) = User.GetRequiredUserContext();
        if (requesterRole == UserRole.Customer && requesterId != id)
            throw new ForbiddenException("Você só tem permissão para visualizar a própria conta.");

        var response = await _userService.GetByIdAsync(id, ct);
        return Ok(response);
    }

    [HttpGet("by-email")]
    [Authorize(Roles = "Operator,Admin")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserByEmail([FromQuery] string email, CancellationToken ct)
    {
        var response = await _userService.GetByEmailAsync(email, ct);
        return Ok(response);
    }

    [HttpPut("{id:long}")]
    [Authorize]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateUserRequest request)
    {
        var (requesterId, requesterRole) = User.GetRequiredUserContext();
        var response = await _userService.UpdateAsync(id, request, requesterId, requesterRole);
        return Ok(response);
    }

    [HttpPatch("{id:long}/status")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeStatus(long id, [FromBody] UpdateUserStatusRequest request)
    {
        var (_, requesterRole) = User.GetRequiredUserContext();
        var response = await _userService.ChangeStatusAsync(id, request, requesterRole);
        return Ok(response);
    }

    [HttpDelete("{id:long}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id)
    {
        var (requesterId, requesterRole) = User.GetRequiredUserContext();
        await _userService.DeleteAsync(id, requesterId, requesterRole);
        return NoContent();
    }
}
