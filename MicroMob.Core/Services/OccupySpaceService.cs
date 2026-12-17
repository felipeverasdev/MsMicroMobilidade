using MicroMob.Core.Domain.Enums;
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

    public async Task<SpaceResponse> ExecuteAsync(
        long id,
        OccupySpaceRequest request,
        long requesterId = 0,
        UserRole requesterRole = UserRole.Admin)
    {
        try
        {
            if (request is null)
                throw new SpaceException("Os dados para ocupação da vaga são obrigatórios.", nameof(request));

            _logger.LogDebug("Vehicle {VehicleId} attempting to occupy parking space with ID {SpaceId}", request.VehicleId, id);

            var space = await _spaceRepository.GetByIdAsync(id);
            if (space is null)
                throw new NotFoundException($"Não foi possível encontrar a vaga de estacionamento com o ID '{id}'.", nameof(id));

            if (requesterRole == UserRole.Operator && space.Station?.UserId != requesterId)
                throw new ForbiddenException("Você só pode ocupar vagas das suas próprias estações.");

            var vehicle = await _vehicleRepository.GetByIdAsync(request.VehicleId);
            if (vehicle is null)
                throw new NotFoundException($"Não foi possível encontrar o veículo com o ID '{request.VehicleId}'.", nameof(request.VehicleId));

            if (requesterRole == UserRole.Customer)
            {
                if (vehicle.CurrentUserId != requesterId || vehicle.Status != VehicleStatus.InUse)
                    throw new ForbiddenException("Você só pode devolver o veículo que está atualmente em seu uso.");
            }
            else if (requesterRole == UserRole.Operator)
            {
                if (vehicle.CurrentUserId.HasValue || vehicle.Status == VehicleStatus.InUse)
                    throw new SpaceException("Não é possível estacionar um veículo que está em uso por um cliente.");
            }

            space.Occupy(vehicle);

            await _spaceRepository.UpdateAsync(space);

            _logger.LogInformation("Parking space {SpaceId} occupied by vehicle {VehicleId}", id, vehicle.Id);
            return space.ToResponse();
        }
        catch (ForbiddenException)
        {
            _logger.LogWarning("User {RequesterId} attempted to occupy space {SpaceId} without permission", requesterId, id);
            throw;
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
