using MicroMob.Core.Interfaces;

namespace MicroMob.Core.Services;

public class DeleteSpaceService
{
    private readonly ISpaceRepository _repository;

    public DeleteSpaceService(ISpaceRepository repository)
    {
        _repository = repository;
    }

    public async Task<bool> ExecuteAsync(Guid id)
    {
        var space = await _repository.GetByIdAsync(id);

        if (space is null)
            return false;

        space.Deactivate();

        await _repository.UpdateAsync(space);

        return true;
    }
}
