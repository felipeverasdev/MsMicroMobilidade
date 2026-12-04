using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class GetAllUsersService
{
    private readonly IUserRepository _repository;
    private readonly ILogger<GetAllUsersService> _logger;

    public GetAllUsersService(IUserRepository repository, ILogger<GetAllUsersService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<IEnumerable<UserSummaryResponse>> ExecuteAsync(UserRole? role = null, UserStatus? status = null)
    {
        try
        {
            if (role.HasValue && !Enum.IsDefined(role.Value))
                throw new UserException("O perfil informado para filtro é inválido.", nameof(role));

            if (status.HasValue && !Enum.IsDefined(status.Value))
                throw new UserException("O status informado para filtro é inválido.", nameof(status));

            _logger.LogDebug("Fetching users with filters Role={UserRole}, Status={UserStatus}", role, status);

            var users = await _repository.GetAllAsync(role, status);
            return users.Select(user => user.ToSummaryResponse());
        }
        catch (UserException ex)
        {
            _logger.LogWarning("Invalid filter while fetching users on field {Field}", ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while fetching users");
            throw;
        }
    }
}
