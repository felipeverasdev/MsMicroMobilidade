using MicroMob.Core.Models;
using MicroMob.Core.Interfaces;

namespace MicroMob.Core.Services;

public class OccupySpaceService
{
    private readonly ISpaceRepository _repository;

    public OccupySpaceService(ISpaceRepository repository)
    {
        _repository = repository;
    }

    public async Task<SpaceResponse?> ExecuteAsync(Guid id, OccupySpaceRequest request)
    {
        var space = await _repository.GetByIdAsync(id);

        if (space == null)
            return null;

        space.Occupy(request.VehicleType);

        await _repository.UpdateAsync(space);

        return new SpaceResponse(
            space.Id, space.StationId, space.Code, space.AllowedVehicleType, space.HasChargingPoint, space.IsOccupied, space.CurrentVehicleType);
    }
}
