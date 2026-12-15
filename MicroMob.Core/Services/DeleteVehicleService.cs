using MicroMob.Core.Interfaces;
using MicroMob.Core.Models.Exceptions;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class DeleteVehicleService
{
    private readonly IVehicleRepository _repository;
    private readonly ILogger<DeleteVehicleService> _logger;

    public DeleteVehicleService(IVehicleRepository repository, ILogger<DeleteVehicleService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task ExecuteAsync(long id)
    {
        try
        {
            _logger.LogDebug("Attempting to delete vehicle with ID {VehicleId}", id);
            var vehicle = await _repository.GetByIdAsync(id);

            if (vehicle is null)
                throw new NotFoundException($"Não foi possível encontrar o veículo com o ID '{id}'.", nameof(id));

            vehicle.Deactivate();

            await _repository.UpdateAsync(vehicle);

            _logger.LogInformation("Vehicle with ID {VehicleId} deactivated successfully", id);
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Vehicle with ID {VehicleId} not found", id);
            throw;
        }
        catch (VehicleException ex)
        {
            _logger.LogWarning("Business rule violation while deleting vehicle {VehicleId}: {Message}", id, ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while deleting vehicle with ID {VehicleId}", id);
            throw;
        }
    }
}
