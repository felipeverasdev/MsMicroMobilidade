using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class GetVehicleService
{
    private readonly IVehicleRepository _repository;
    private readonly ILogger<GetVehicleService> _logger;

    public GetVehicleService(IVehicleRepository repository, ILogger<GetVehicleService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<VehicleResponse> ExecuteAsync(long id, CancellationToken ct = default)
    {
        try
        {
            _logger.LogDebug("Fetching vehicle with ID {VehicleId}", id);
            var vehicle = await _repository.GetByIdAsync(id, ct);

            if (vehicle is null)
                throw new NotFoundException($"Não foi possível encontrar o veículo com o ID '{id}'.", nameof(id));

            return vehicle.ToResponse();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Vehicle with ID {VehicleId} not found", id);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while fetching vehicle with ID {VehicleId}", id);
            throw;
        }
    }
}
