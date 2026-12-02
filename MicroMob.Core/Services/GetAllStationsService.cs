using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Mappings;

namespace MicroMob.Core.Services;

public class GetAllStationsService
{
    private readonly IStationRepository _repository;

    public GetAllStationsService(IStationRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<StationResponse>> ExecuteAsync()
    {
        var stations = await _repository.GetAllAsync();

        return stations.Select(station => station.ToResponse());
    }
}
