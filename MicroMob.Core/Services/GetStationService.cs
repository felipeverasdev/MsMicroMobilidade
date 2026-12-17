using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class GetStationService
{
    private readonly IStationRepository _repository;
    private readonly ILogger<GetStationService> _logger;

    public GetStationService(IStationRepository repository, ILogger<GetStationService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<StationResponse> ExecuteAsync(long id, CancellationToken ct = default)
    {
        try
        {
            _logger.LogDebug("Attempting to fetch station with ID {StationId}", id);
            var station = await _repository.GetByIdWithSpacesAsync(id, ct);

            if (station is null)
                throw new NotFoundException($"Não foi possível encontrar a estação com o ID '{id}'.", nameof(id));

            return station.ToResponse();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Station with ID {StationId} not found", id);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while fetching station with ID {StationId}", id);
            throw;
        }
    }
}
