using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class ReleaseSpaceService
{
    private readonly ISpaceRepository _repository;
    private readonly IVehicleRepository _vehicleRepository;
    private readonly ILogger<ReleaseSpaceService> _logger;

    public ReleaseSpaceService(
        ISpaceRepository repository,
        IVehicleRepository vehicleRepository,
        ILogger<ReleaseSpaceService> logger)
    {
        _repository = repository;
        _vehicleRepository = vehicleRepository;
        _logger = logger;
    }

    public async Task<SpaceResponse> ExecuteAsync(
        long id,
        long requesterId = 0,
        UserRole requesterRole = UserRole.Admin)
    {
        try
        {
            _logger.LogDebug("Attempting to release parking space with ID {SpaceId}", id);
            var space = await _repository.GetByIdAsync(id);

            if (space is null)
                throw new NotFoundException($"Não foi possível encontrar a vaga de estacionamento com o ID '{id}'.", nameof(id));

            if (requesterRole == UserRole.Customer)
            {
                if (await _vehicleRepository.ExistsByCurrentUserIdAsync(requesterId))
                    throw new SpaceException("Você já possui um veículo em uso. Devolva-o antes de retirar outro.");

                space.ReleaseForCustomer(requesterId);
            }
            else if (requesterRole == UserRole.Operator)
            {
                if (space.Station?.UserId != requesterId)
                    throw new ForbiddenException("Você só pode liberar vagas das suas próprias estações.");

                space.Release();
            }
            else
            {
                space.Release();
            }

            await _repository.UpdateAsync(space);

            _logger.LogInformation("Parking space released successfully");
            return space.ToResponse();
        }
        catch (ForbiddenException)
        {
            _logger.LogWarning("User {RequesterId} attempted to release space {SpaceId} without permission", requesterId, id);
            throw;
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Parking space with ID {SpaceId} not found", id);
            throw;
        }
        catch (SpaceException ex)
        {
            _logger.LogWarning("Business rule violation while releasing parking space: {Message}", ex.Message);
            throw;
        }
        catch (VehicleException ex)
        {
            _logger.LogWarning("Vehicle rule violation while releasing parking space: {Message}", ex.Message);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while releasing the parking space");
            throw;
        }
    }
}
