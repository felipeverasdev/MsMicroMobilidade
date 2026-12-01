using MicroMob.Core.Models;
using MicroMob.Core.Interfaces;

namespace MicroMob.Core.Services;

public class ReleaseSpaceService
{
    private readonly ISpaceRepository _repository;

    public ReleaseSpaceService(ISpaceRepository repository)
    {
        _repository = repository;
    }

    public async Task<SpaceResponse?> ExecuteAsync(Guid id)
    {
        var space = await _repository.GetByIdAsync(id);

        if (space is null)
            return null;

        space.Release();

        await _repository.UpdateAsync(space);

        return new SpaceResponse(
            space.Id, space.StationId, space.Code, space.AllowedVehicleType, space.HasChargingPoint, space.IsOccupied, space.CurrentVehicleType);
    }
}
