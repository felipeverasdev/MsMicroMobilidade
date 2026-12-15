using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class CreateVehicleService
{
    private readonly IVehicleRepository _repository;
    private readonly ILogger<CreateVehicleService> _logger;

    public CreateVehicleService(IVehicleRepository repository, ILogger<CreateVehicleService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<VehicleResponse> ExecuteAsync(CreateVehicleRequest request)
    {
        try
        {
            if (request is null)
                throw new VehicleException("Os dados do veículo são obrigatórios.", nameof(request));

            var normalizedSerialCode = request.SerialCode?.Trim().ToUpperInvariant() ?? string.Empty;
            _logger.LogDebug("Attempting to create vehicle with serial code {SerialCode}", normalizedSerialCode);

            if (!string.IsNullOrWhiteSpace(normalizedSerialCode) && await _repository.ExistsBySerialCodeAsync(normalizedSerialCode))
                throw new ConflictException($"Já existe um veículo cadastrado com o código de série '{normalizedSerialCode}'.", nameof(request.SerialCode));

            var vehicle = new Vehicle(
                request.Category,
                request.Model,
                normalizedSerialCode,
                request.IsElectric,
                request.BatteryLevel);

            await _repository.AddAsync(vehicle);

            _logger.LogInformation("Vehicle created successfully with ID {VehicleId}", vehicle.Id);
            return vehicle.ToResponse();
        }
        catch (ConflictException ex)
        {
            _logger.LogWarning("Conflict while creating vehicle: {Message}", ex.Message);
            throw;
        }
        catch (VehicleException ex)
        {
            _logger.LogWarning("Business rule violation while creating vehicle on field {Field}", ex.ParamName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while creating the vehicle");
            throw;
        }
    }
}
