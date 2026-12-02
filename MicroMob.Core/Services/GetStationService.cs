using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Mappings;

namespace MicroMob.Core.Services;

public class GetStationService
{
    private readonly IStationRepository _repository;

    public GetStationService(IStationRepository repository)
    {
        _repository = repository;
    }

    public async Task<StationResponse?> ExecuteAsync(long id)
    {
        var station = await _repository.GetByIdWithSpacesAsync(id);

        if (station is null)
            return null;

        return station.ToResponse();
    }
}
