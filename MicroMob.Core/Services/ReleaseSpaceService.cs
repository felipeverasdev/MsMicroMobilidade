using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Mappings;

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

        return space.ToResponse();
    }
}
