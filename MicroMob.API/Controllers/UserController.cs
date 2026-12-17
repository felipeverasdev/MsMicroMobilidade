using System.Security.Claims;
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
    private readonly CreateUserService _createUserService;
    private readonly GetAllUsersService _getAllUsersService;
    private readonly GetUserService _getUserService;
    private readonly UpdateUserService _updateUserService;
    private readonly ChangeUserStatusService _changeUserStatusService;
    private readonly DeleteUserService _deleteUserService;

    public UserController(
        CreateUserService createUserService,
        GetAllUsersService getAllUsersService,
        GetUserService getUserService,
        UpdateUserService updateUserService,
        ChangeUserStatusService changeUserStatusService,
        DeleteUserService deleteUserService)
    {
        _createUserService = createUserService;
        _getAllUsersService = getAllUsersService;
        _getUserService = getUserService;
        _updateUserService = updateUserService;
        _changeUserStatusService = changeUserStatusService;
        _deleteUserService = deleteUserService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateUserRequest request)
    {
        var response = await _createUserService.ExecuteAsync(request);

        return CreatedAtAction(nameof(GetUserById), new { id = response.Id }, response);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PaginationResponse<UserSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAllUsers(
        [FromQuery] PaginationRequest pagination,
        [FromQuery] UserRole? role = null,
        [FromQuery] UserStatus? status = null,
        CancellationToken ct = default)
    {
        var response = await _getAllUsersService.ExecuteAsync(pagination, role, status, ct);
        return Ok(response);
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserById(long id, CancellationToken ct)
    {
        var response = await _getUserService.ExecuteAsync(id, ct);
        return Ok(response);
    }

    [HttpGet("by-email")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserByEmail([FromQuery] string email, CancellationToken ct)
    {
        var response = await _getUserService.GetByEmailAsync(email, ct);
        return Ok(response);
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateUserRequest request)
    {
        var response = await _updateUserService.ExecuteAsync(id, request);
        return Ok(response);
    }

    [HttpPatch("{id:long}/status")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeStatus(long id, [FromBody] UpdateUserStatusRequest request)
    {
        var response = await _changeUserStatusService.ExecuteAsync(id, request);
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
        var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        var rawRole = User.FindFirstValue(ClaimTypes.Role);

        if (!long.TryParse(rawUserId, out var requesterId) ||
            !Enum.TryParse<UserRole>(rawRole, out var requesterRole))
        {
            throw new UnauthorizedException("Token de autenticação inválido.");
        }

        await _deleteUserService.ExecuteAsync(id, requesterId, requesterRole);
        return NoContent();
    }
}
