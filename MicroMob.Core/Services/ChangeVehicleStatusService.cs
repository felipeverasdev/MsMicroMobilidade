using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class ChangeVehicleStatusService
{
    private readonly IVehicleRepository _repository;
    private readonly ILogger<ChangeVehicleStatusService> _logger;

    public ChangeVehicleStatusService(IVehicleRepository repository, ILogger<ChangeVehicleStatusService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<VehicleResponse> ExecuteAsync(long id, UpdateVehicleStatusRequest request)
    {
        try
        {
            if (request is null)
                throw new VehicleException("Os dados de status do veículo são obrigatórios.", nameof(request));

            _logger.LogDebug("Attempting to change status for vehicle {VehicleId} to {NewStatus}", id, request.Status);
            var vehicle = await _repository.GetByIdAsync(id);

            if (vehicle is null)
                throw new NotFoundException($"Não foi possível encontrar o veículo com o ID '{id}'.", nameof(id));

            var previousStatus = vehicle.Status;
            vehicle.ChangeStatus(request.Status);

            if (vehicle.Status != previousStatus)
            {
                await _repository.UpdateAsync(vehicle);
                _logger.LogInformation("Vehicle {VehicleId} status changed from {PreviousStatus} to {NewStatus}", id, previousStatus, vehicle.Status);
            }

            return vehicle.ToResponse();
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Vehicle with ID {VehicleId} not found", id);
            throw;
        }
        catch (VehicleException ex)
        {
            _logger.LogWarning("Business rule violation while changing status for vehicle {VehicleId} on field {Field}", id, ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while changing status for vehicle with ID {VehicleId}", id);
            throw;
        }
    }
}
