using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class ChangeUserStatusService
{
    private readonly IUserRepository _repository;
    private readonly ILogger<ChangeUserStatusService> _logger;

    public ChangeUserStatusService(IUserRepository repository, ILogger<ChangeUserStatusService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<UserResponse> ExecuteAsync(
        long id,
        UpdateUserStatusRequest request,
        UserRole requesterRole = UserRole.Admin)
    {
        try
        {
            if (request is null)
                throw new UserException("Os dados de status do usuário são obrigatórios.", nameof(request));

            if (requesterRole != UserRole.Admin)
                throw new ForbiddenException("Apenas o administrador pode alterar o status de usuários.");

            _logger.LogDebug("Attempting to change status for user with ID {UserId} to {NewStatus}", id, request.Status);
            var user = await _repository.GetByIdAsync(id);

            if (user is null)
                throw new NotFoundException($"Não foi possível encontrar o usuário com o ID '{id}'.", nameof(id));

            var previousStatus = user.Status;
            user.ChangeStatus(request.Status);

            if (user.Status != previousStatus)
            {
                await _repository.UpdateAsync(user);
                _logger.LogInformation("User {UserId} status changed from {PreviousStatus} to {NewStatus}", id, previousStatus, user.Status);
            }
            else
            {
                _logger.LogDebug("User {UserId} already has status {Status}; skipping persistence update", id, user.Status);
            }

            return user.ToResponse();
        }
        catch (ForbiddenException)
        {
            _logger.LogWarning("Unauthorized attempt to change status of user {UserId} by role {RequesterRole}", id, requesterRole);
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("User with ID {UserId} not found", id);
            throw;
        }
        catch (UserException ex)
        {
            _logger.LogWarning("Business rule violation while changing status for user {UserId} on field {Field}", id, ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while changing status for user with ID {UserId}", id);
            throw;
        }
    }
}
