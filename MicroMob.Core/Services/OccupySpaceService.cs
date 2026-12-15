using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class OccupySpaceService
{
    private readonly ISpaceRepository _spaceRepository;
    private readonly IVehicleRepository _vehicleRepository;
    private readonly ILogger<OccupySpaceService> _logger;

    public OccupySpaceService(
        ISpaceRepository spaceRepository,
        IVehicleRepository vehicleRepository,
        ILogger<OccupySpaceService> logger)
    {
        _spaceRepository = spaceRepository;
        _vehicleRepository = vehicleRepository;
        _logger = logger;
    }

    public async Task<SpaceResponse> ExecuteAsync(long id, OccupySpaceRequest request)
    {
        try
        {
            if (request is null)
                throw new SpaceException("Os dados para ocupação da vaga são obrigatórios.", nameof(request));

            _logger.LogDebug("Vehicle {VehicleId} attempting to occupy parking space with ID {SpaceId}", request.VehicleId, id);

            var space = await _spaceRepository.GetByIdAsync(id);
            if (space is null)
                throw new NotFoundException($"Não foi possível encontrar a vaga de estacionamento com o ID '{id}'.", nameof(id));

            var vehicle = await _vehicleRepository.GetByIdAsync(request.VehicleId);
            if (vehicle is null)
                throw new NotFoundException($"Não foi possível encontrar o veículo com o ID '{request.VehicleId}'.", nameof(request.VehicleId));

            space.Occupy(vehicle);

            await _spaceRepository.UpdateAsync(space);

            _logger.LogInformation("Parking space {SpaceId} occupied by vehicle {VehicleId}", id, vehicle.Id);
            return space.ToResponse();
        }
        catch (NotFoundException ex)
        {
            _logger.LogWarning("Resource not found while occupying parking space {SpaceId}: {Message}", id, ex.Message);
            throw;
        }
        catch (SpaceException ex)
        {
            _logger.LogWarning("Business rule violation while occupying parking space: {Message}", ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while occupying the parking space");
            throw;
        }
    }
}
