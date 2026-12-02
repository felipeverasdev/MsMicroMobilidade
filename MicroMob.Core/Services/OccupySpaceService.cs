using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Mappings;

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

        if (space is null)
            return null;

        space.Occupy(request.VehicleType);

        await _repository.UpdateAsync(space);

        return space.ToResponse();
    }
}
