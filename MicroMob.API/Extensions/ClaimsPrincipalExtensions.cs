using System.Security.Claims;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Models.Exceptions;

namespace MicroMob.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static (long UserId, UserRole Role) GetRequiredUserContext(this ClaimsPrincipal user)
    {
        var rawUserId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        var rawRole = user.FindFirstValue(ClaimTypes.Role);

        if (!long.TryParse(rawUserId, out var userId) ||
            userId <= 0 ||
            !Enum.TryParse<UserRole>(rawRole, out var role))
        {
            throw new UnauthorizedException("Token de autenticação inválido.");
        }

        return (userId, role);
    }

    public static UserRole? TryGetUserRole(this ClaimsPrincipal user)
    {
        if (user.Identity?.IsAuthenticated != true)
            return null;

        var rawRole = user.FindFirstValue(ClaimTypes.Role);
        if (!Enum.TryParse<UserRole>(rawRole, out var role))
            throw new UnauthorizedException("Token de autenticação inválido.");

        return role;
    }
}
