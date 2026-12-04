using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class OccupySpaceService
{
    private readonly ISpaceRepository _repository;
    private readonly ILogger<OccupySpaceService> _logger;

    public OccupySpaceService(ISpaceRepository repository, ILogger<OccupySpaceService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<SpaceResponse> ExecuteAsync(long id, OccupySpaceRequest request)
    {
        try
        {
            _logger.LogDebug("Vehicle {VehicleType} attempting to occupy parking space with ID {SpaceId}", request.VehicleType, id);
            var space = await _repository.GetByIdAsync(id);

            if (space is null)
                throw new NotFoundException($"Não foi possível encontrar a vaga de estacionamento com o ID '{id}'.", nameof(id));

            space.Occupy(request.VehicleType);

            await _repository.UpdateAsync(space);

            _logger.LogInformation("Parking space occupied successfully");
            return space.ToResponse();
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Parking space with ID {SpaceId} not found", id);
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
