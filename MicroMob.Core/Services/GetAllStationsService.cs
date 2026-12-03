using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Mappings;
using Microsoft.Extensions.Logging;

namespace MicroMob.Core.Services;

public class GetAllStationsService
{
    private readonly IStationRepository _repository;
    private readonly ILogger<GetAllStationsService> _logger;

    public GetAllStationsService(IStationRepository repository, ILogger<GetAllStationsService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<IEnumerable<StationResponse>> ExecuteAsync()
    {
        try
        {
            _logger.LogDebug("Fetching all stations");
            var stations = await _repository.GetAllAsync();

            return stations.Select(station => station.ToResponse());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unexpected error occurred while fetching stations");
            throw;
        }
    }
}
