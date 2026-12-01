using MicroMob.Core.Models;
using MicroMob.Core.Interfaces;

namespace MicroMob.Core.Services;

public class GetSpaceService
{
    private readonly ISpaceRepository _repository;

    public GetSpaceService(ISpaceRepository repository)
    {
        _repository = repository;
    }

    public async Task<SpaceResponse?> ExecuteAsync(Guid id)
    {
        var space = await _repository.GetByIdAsync(id);

        if (space == null)
            return null;

        return new SpaceResponse(
            space.Id,
            space.StationId,
            space.Code,
            space.AllowedVehicleType,
            space.HasChargingPoint,
            space.IsOccupied,
            space.CurrentVehicleType
            );
    }
}
