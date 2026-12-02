using MicroMob.Core.Interfaces;

namespace MicroMob.Core.Services;

public class DeleteStationService
{
    private readonly IStationRepository _repository;

    public DeleteStationService(IStationRepository repository)
    {
        _repository = repository;
    }

    public async Task<bool> ExecuteAsync(long id)
    {
        var station = await _repository.GetByIdWithSpacesAsync(id);

        if (station is null)
            return false;

        station.Deactivate();

        await _repository.UpdateAsync(station);

        return true;
    }
}
