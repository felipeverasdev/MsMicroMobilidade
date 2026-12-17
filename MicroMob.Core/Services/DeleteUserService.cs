using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models.Exceptions;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class DeleteUserService
{
    private readonly IUserRepository _repository;
    private readonly IVehicleRepository _vehicleRepository;
    private readonly ILogger<DeleteUserService> _logger;

    public DeleteUserService(
        IUserRepository repository,
        IVehicleRepository vehicleRepository,
        ILogger<DeleteUserService> logger)
    {
        _repository = repository;
        _vehicleRepository = vehicleRepository;
        _logger = logger;
    }

    public async Task ExecuteAsync(long id, long requesterId, UserRole requesterRole)
    {
        try
        {
            if (requesterRole != UserRole.Admin && requesterId != id)
                throw new ForbiddenException("Você só tem permissão para excluir a própria conta.");

            _logger.LogDebug("Attempting to delete user with ID {UserId}", id);
            var user = await _repository.GetByIdWithStationsAsync(id);

            if (user is null)
                throw new NotFoundException($"Não foi possível encontrar o usuário com o ID '{id}'.", nameof(id));

            if (user.Role == UserRole.Admin)
                throw new UserException("Não é possível excluir a conta do administrador principal.");

            if (await _vehicleRepository.ExistsByCurrentUserIdAsync(id))
                throw new UserException("Não é possível excluir um usuário que ainda possui um veículo em uso.");

            user.Deactivate();

            await _repository.UpdateAsync(user);

            _logger.LogInformation("User with ID {UserId} deleted successfully", id);
        }
        catch (ForbiddenException)
        {
            _logger.LogWarning("User {RequesterId} attempted to delete user {TargetUserId} without permission", requesterId, id);
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("User with ID {UserId} not found", id);
            throw;
        }
        catch (UserException ex)
        {
            _logger.LogWarning("Business rule violation while deleting user {UserId} on field {Field}", id, ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while deleting user with ID {UserId}", id);
            throw;
        }
    }
}
