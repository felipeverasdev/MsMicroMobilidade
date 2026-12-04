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

    public async Task<UserResponse> ExecuteAsync(Guid id)
    {
        try
        {
            _logger.LogDebug("Attempting to fetch user with ID {UserId}", id);
            var user = await _repository.GetByIdAsync(id);

            if (user is null)
                throw new NotFoundException($"Não foi possível encontrar o usuário com o ID '{id}'.", nameof(id));

            return user.ToResponse();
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
}
