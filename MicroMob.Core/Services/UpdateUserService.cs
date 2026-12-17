using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class UpdateUserService
{
    private readonly IUserRepository _repository;
    private readonly ILogger<UpdateUserService> _logger;

    public UpdateUserService(IUserRepository repository, ILogger<UpdateUserService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<UserResponse> ExecuteAsync(
        long id,
        UpdateUserRequest request,
        long requesterId = 0,
        UserRole requesterRole = UserRole.Admin)
    {
        try
        {
            if (request is null)
                throw new UserException("Os dados para atualização do usuário são obrigatórios.", nameof(request));

            if (requesterRole != UserRole.Admin && requesterId != id)
                throw new ForbiddenException("Você só tem permissão para editar a própria conta.");

            _logger.LogDebug("Attempting to update user with ID {UserId}", id);
            var user = await _repository.GetByIdAsync(id);

            if (user is null)
                throw new NotFoundException($"Não foi possível encontrar o usuário com o ID '{id}'.", nameof(id));

            if (requesterRole != UserRole.Admin && request.Role != user.Role)
                throw new ForbiddenException("Apenas o administrador pode alterar o perfil de um usuário.");

            if (request.Address is null)
                throw new UserException("O endereço do usuário é obrigatório.", nameof(request.Address));

            if (request.Role == UserRole.Admin && user.Role != UserRole.Admin)
                throw new UserException("Não é permitido promover um usuário para o perfil de administrador.", "role");

            var newEmail = Email.Create(request.Email);
            var newAddress = request.Address.ToDomain();

            if (newEmail != user.Email && await _repository.ExistsByEmailExcludingIdAsync(newEmail, id))
                throw new ConflictException("Já existe outro usuário cadastrado com o e-mail informado.", nameof(request.Email));

            user.UpdateDetails(request.FullName, newEmail, newAddress, request.Role);

            await _repository.UpdateAsync(user);

            _logger.LogInformation("User with ID {UserId} updated successfully", id);
            return user.ToResponse();
        }
        catch (ForbiddenException)
        {
            _logger.LogWarning("User {RequesterId} attempted to update user {TargetUserId} without permission", requesterId, id);
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("User with ID {UserId} not found", id);
            throw;
        }
        catch (ConflictException ex)
        {
            _logger.LogWarning("Conflict while updating user {UserId} on field {Field}", id, ex.ParamName);
            throw;
        }
        catch (UserException ex)
        {
            _logger.LogWarning("Business rule violation while updating user {UserId} on field {Field}", id, ex.ParamName);
            throw;
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning("Invalid address while updating user {UserId} on field {Field}", id, ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while updating user with ID {UserId}", id);
            throw;
        }
    }
}
