using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class GetUserService
{
    private readonly IUserRepository _repository;
    private readonly ILogger<GetUserService> _logger;

    public GetUserService(IUserRepository repository, ILogger<GetUserService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<UserResponse> ExecuteAsync(long id, CancellationToken ct = default)
    {
        try
        {
            _logger.LogDebug("Attempting to fetch user with ID {UserId}", id);
            var user = await _repository.GetByIdAsync(id, ct);

            if (user is null)
                throw new NotFoundException($"Não foi possível encontrar o usuário com o ID '{id}'.", nameof(id));

            return user.ToResponse();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("User with ID {UserId} not found", id);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while fetching user with ID {UserId}", id);
            throw;
        }
    }

    public async Task<UserResponse> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        try
        {
            _logger.LogDebug("Attempting to fetch user with email {UserEmail}", email);
            var emailVO = Email.Create(email);

            var user = await _repository.GetByEmailAsync(emailVO, ct);
            if (user is null)
                throw new NotFoundException($"Não foi possível encontrar o usuário com o email '{email}'.", nameof(email));

            return user.ToResponse();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("User with email {UserEmail} not found", email);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while fetching user with email {UserEmail}", email);
            throw;
        }
    }
}
