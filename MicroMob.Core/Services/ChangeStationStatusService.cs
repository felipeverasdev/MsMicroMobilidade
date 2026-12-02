using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Mappings;

namespace MicroMob.Core.Services;

public class ChangeStationStatusService
{
    private readonly IStationRepository _repository;

    public ChangeStationStatusService(IStationRepository repository)
    {
        _repository = repository;
    }

    public async Task<StationResponse?> ExecuteAsync(long id, UpdateStationStatusRequest request)
    {
        var station = await _repository.GetByIdWithSpacesAsync(id);

        if (station is null)
            return null;

        station.ChangeStatus(request.Status);

        await _repository.UpdateAsync(station);

        return station.ToResponse();
    }
}
