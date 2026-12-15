using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class UpdateVehicleService
{
    private readonly IVehicleRepository _repository;
    private readonly ILogger<UpdateVehicleService> _logger;

    public UpdateVehicleService(IVehicleRepository repository, ILogger<UpdateVehicleService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<VehicleResponse> ExecuteAsync(long id, UpdateVehicleRequest request)
    {
        try
        {
            if (request is null)
                throw new VehicleException("Os dados para atualização do veículo são obrigatórios.", nameof(request));

            _logger.LogDebug("Attempting to update vehicle with ID {VehicleId}", id);
            var vehicle = await _repository.GetByIdAsync(id);

            if (vehicle is null)
                throw new NotFoundException($"Não foi possível encontrar o veículo com o ID '{id}'.", nameof(id));

            var normalizedSerialCode = request.SerialCode?.Trim().ToUpperInvariant() ?? string.Empty;

            if (!string.IsNullOrWhiteSpace(normalizedSerialCode) && await _repository.ExistsBySerialCodeExcludingIdAsync(normalizedSerialCode, id))
                throw new ConflictException($"Já existe outro veículo cadastrado com o código de série '{normalizedSerialCode}'.", nameof(request.SerialCode));

            vehicle.UpdateDetails(
                request.Category,
                request.Model,
                normalizedSerialCode,
                request.IsElectric,
                request.BatteryLevel);

            await _repository.UpdateAsync(vehicle);

            _logger.LogInformation("Vehicle with ID {VehicleId} updated successfully", id);
            return vehicle.ToResponse();
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Vehicle with ID {VehicleId} not found", id);
            throw;
        }
        catch (ConflictException ex)
        {
            _logger.LogWarning("Conflict while updating vehicle {VehicleId}: {Message}", id, ex.Message);
            throw;
        }
        catch (VehicleException ex)
        {
            _logger.LogWarning("Business rule violation while updating vehicle {VehicleId} on field {Field}", id, ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while updating vehicle with ID {VehicleId}", id);
            throw;
        }
    }
}
