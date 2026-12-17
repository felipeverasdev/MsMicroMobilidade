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

    public async Task<PaginationResponse<UserSummaryResponse>> ExecuteAsync(
        PaginationRequest? pagination = null,
        UserRole? role = null,
        UserStatus? status = null,
        CancellationToken ct = default)
    {
        try
        {
            if (role.HasValue && !Enum.IsDefined(role.Value))
                throw new UserException("A função informada no filtro é inválida.", nameof(role));

            if (status.HasValue && !Enum.IsDefined(status.Value))
                throw new UserException("O status informado no filtro é inválido.", nameof(status));

            var effectivePagination = pagination ?? new PaginationRequest();

            _logger.LogDebug("Fetching users with filters Role={UserRole}, Status={UserStatus}, Page={Page}, PageSize={PageSize}", role, status, effectivePagination.Page, effectivePagination.PageSize);

            var (users, totalCount) = await _repository.GetAllAsync(effectivePagination, role, status, ct);
            var mapped = users.Select(user => user.ToSummaryResponse()).ToList();

            return new PaginationResponse<UserSummaryResponse>(mapped, effectivePagination.Page, effectivePagination.PageSize, totalCount);
        }
        catch (OperationCanceledException)
        {
            throw;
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
