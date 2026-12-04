using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class ReleaseSpaceService
{
    private readonly ISpaceRepository _repository;
    private readonly ILogger<ReleaseSpaceService> _logger;

    public ReleaseSpaceService(ISpaceRepository repository, ILogger<ReleaseSpaceService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<SpaceResponse> ExecuteAsync(long id)
    {
        try
        {
            _logger.LogDebug("Attempting to release parking space with ID {SpaceId}", id);
            var space = await _repository.GetByIdAsync(id);

            if (space is null)
                throw new NotFoundException($"Não foi possível encontrar a vaga de estacionamento com o ID '{id}'.", nameof(id));

            space.Release();

            await _repository.UpdateAsync(space);

            _logger.LogInformation("Parking space released successfully");
            return space.ToResponse();
        }
        catch (NotFoundException)
        {
            _logger.LogWarning("Parking space with ID {SpaceId} not found", id);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while releasing the parking space");
            throw;
        }
    }
}
