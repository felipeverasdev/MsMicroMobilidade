using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class ChangeStationStatusService
{
    private readonly IStationRepository _repository;
    private readonly ILogger<ChangeStationStatusService> _logger;

    public ChangeStationStatusService(IStationRepository repository, ILogger<ChangeStationStatusService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<StationResponse> ExecuteAsync(long id, UpdateStationStatusRequest request)
    {
        try
        {
            _logger.LogDebug("Attempting to change status for station with ID {StationId} to {NewStatus}", id, request.Status);
            var station = await _repository.GetByIdWithSpacesAsync(id);

            if (station is null)
                throw new NotFoundException($"Não foi possível encontrar a estação com o ID '{id}'.", nameof(id));

            station.ChangeStatus(request.Status);

            await _repository.UpdateAsync(station);

            _logger.LogInformation("Station status changed successfully");
            return station.ToResponse();
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Station with ID {StationId} not found", id);
            throw;
        }
        catch (StationException ex)
        {
            _logger.LogWarning("Business rule violation while changing station status: {Message}", ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while changing station status");
            throw;
        }
    }
}
