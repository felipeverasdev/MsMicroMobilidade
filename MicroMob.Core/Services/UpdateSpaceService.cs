using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;

namespace MicroMob.Core.Services;

public class UpdateSpaceService
{
    private readonly ISpaceRepository _repository;

    public UpdateSpaceService(ISpaceRepository repository)
    {
        _repository = repository;
    }

    public async Task<SpaceResponse?> ExecuteAsync(Guid id, UpdateSpaceRequest request)
    {
        var space = await _repository.GetByIdAsync(id);

        if (space is null)
            return null;

        var normalizedCode = request.Code?.Trim().ToUpperInvariant() ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(normalizedCode) && await _repository.ExistsByCodeExcludingIdAsync(normalizedCode, id))
            throw new SpaceException($"Já existe outra vaga cadastrada com o código '{normalizedCode}'.", nameof(request.Code));

        space.UpdateDetails(normalizedCode, request.AllowedVehicleType, request.HasChargingPoint);

        await _repository.UpdateAsync(space);

        return space.ToResponse();
    }
}
