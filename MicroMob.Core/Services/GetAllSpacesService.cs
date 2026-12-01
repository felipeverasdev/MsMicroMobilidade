using MicroMob.Core.Models;
using MicroMob.Core.Interfaces;

namespace MicroMob.Core.Services;

public class GetAllSpacesService
{
    private readonly ISpaceRepository _repository;

    public GetAllSpacesService(ISpaceRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<SpaceResponse>> ExecuteAsync()
    {
        var spaces = await _repository.GetAllAsync();

        return spaces.Select(space => new SpaceResponse(
            space.Id,
            space.StationId,
            space.Code,
            space.AllowedVehicleType,
            space.HasChargingPoint,
            space.IsOccupied,
            space.CurrentVehicleType
            ));
    }
}
