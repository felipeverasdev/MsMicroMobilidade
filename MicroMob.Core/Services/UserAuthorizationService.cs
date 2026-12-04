using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models.Exceptions;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class UserAuthorizationService
{
    private readonly IUserRepository _userRepository;
    private readonly ILogger<UserAuthorizationService> _logger;

    public UserAuthorizationService(IUserRepository userRepository, ILogger<UserAuthorizationService> logger)
    {
        _userRepository = userRepository;
        _logger = logger;
    }

    public async Task EnsureUserHasRoleAsync(long userId, params UserRole[] allowedRoles)
    {
        if (userId <= 0)
        {
            _logger.LogWarning("Authorization rejected due to invalid user ID");
            throw new ForbiddenException("Identificação de usuário inválida para realizar esta operação.");
        }

        var user = await _userRepository.GetByIdAsync(userId);

        if (user is null)
        {
            _logger.LogWarning("Authorization rejected because user ID {UserId} was not found", userId);
            throw new ForbiddenException("Usuário solicitante não encontrado ou excluído.");
        }

        if (!user.IsActive || user.Status != UserStatus.Active)
        {
            _logger.LogWarning("Authorization rejected because user ID {UserId} has status {UserStatus}", userId, user.Status);
            throw new ForbiddenException("Usuários inativos não têm permissão para realizar esta operação.");
        }

        if (allowedRoles is null || !allowedRoles.Contains(user.Role))
        {
            _logger.LogWarning("Authorization rejected for user ID {UserId} with role {UserRole}", userId, user.Role);
            throw new ForbiddenException("O usuário não possui permissão para realizar esta operação.");
        }
    }
}
