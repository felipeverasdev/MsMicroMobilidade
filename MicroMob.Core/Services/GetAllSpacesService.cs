using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class GetAllSpacesService
{
    private readonly ISpaceRepository _repository;
    private readonly ILogger<GetAllSpacesService> _logger;

    public GetAllSpacesService(ISpaceRepository repository, ILogger<GetAllSpacesService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<IEnumerable<SpaceResponse>> ExecuteAsync(long? stationId = null)
    {
        try
        {
            _logger.LogDebug("Fetching all parking spaces (StationId: {StationId})", stationId);
            var spaces = await _repository.GetAllAsync(stationId);

            return spaces.Select(space => space.ToResponse());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while fetching parking spaces");
            throw;
        }
    }
}
