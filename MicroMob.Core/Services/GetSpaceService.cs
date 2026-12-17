using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class GetSpaceService
{
    private readonly ISpaceRepository _repository;
    private readonly ILogger<GetSpaceService> _logger;

    public GetSpaceService(ISpaceRepository repository, ILogger<GetSpaceService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<SpaceResponse> ExecuteAsync(long id, CancellationToken ct = default)
    {
        try
        {
            _logger.LogDebug("Attempting to fetch parking space with ID {SpaceId}", id);
            var space = await _repository.GetByIdAsync(id, ct);

            if (space is null)
                throw new NotFoundException($"Não foi possível encontrar a vaga de estacionamento com o ID '{id}'.", nameof(id));

            return space.ToResponse();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Parking space with ID {SpaceId} not found", id);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while fetching parking space with ID {SpaceId}", id);
            throw;
        }
    }
}
