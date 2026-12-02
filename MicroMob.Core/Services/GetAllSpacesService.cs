using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Mappings;

namespace MicroMob.Core.Services;

public class GetAllSpacesService
{
    private readonly ISpaceRepository _repository;

    public GetAllSpacesService(ISpaceRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<SpaceResponse>> ExecuteAsync(long? stationId = null)
    {
        var spaces = await _repository.GetAllAsync(stationId);

        return spaces.Select(space => space.ToResponse());
    }
}
