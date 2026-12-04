using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace MicroMob.API.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
public sealed class RequireUserRoleAttribute : TypeFilterAttribute
{
    public const string UserIdHeaderName = "X-User-Id";

    public RequireUserRoleAttribute(params UserRole[] allowedRoles)
        : base(typeof(RequireUserRoleFilter))
    {
        Arguments = [allowedRoles];
    }

    private sealed class RequireUserRoleFilter : IAsyncActionFilter
    {
        private readonly UserAuthorizationService _authorizationService;
        private readonly UserRole[] _allowedRoles;

        public RequireUserRoleFilter(UserAuthorizationService authorizationService, UserRole[] allowedRoles)
        {
            _authorizationService = authorizationService;
            _allowedRoles = allowedRoles;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            if (!context.HttpContext.Request.Headers.TryGetValue(UserIdHeaderName, out var rawUserId) ||
                !long.TryParse(rawUserId.FirstOrDefault(), out var userId) ||
                userId <= 0)
            {
                throw new ForbiddenException(
                    $"O cabeçalho '{UserIdHeaderName}' com um ID de usuário válido é obrigatório para realizar esta operação.",
                    UserIdHeaderName);
            }

            await _authorizationService.EnsureUserHasRoleAsync(userId, _allowedRoles);
            await next();
        }
    }
}
