using MicroMob.Core.Models;
using MicroMob.Core.Interfaces;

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

        if (space == null)
            return null;

        var normalizedCode = request.Code?.Trim().ToUpper() ?? string.Empty;

        if (await _repository.ExistsByCodeExcludingIdAsync(normalizedCode, id))
            throw new InvalidOperationException($"Já existe outra vaga cadastrada com o código '{normalizedCode}'.");

        space.UpdateDetails(normalizedCode, request.AllowedVehicleType, request.HasChargingPoint);

        await _repository.UpdateAsync(space);

        return new SpaceResponse(
            space.Id, space.StationId,  space.Code, space.AllowedVehicleType, space.HasChargingPoint, space.IsOccupied, space.CurrentVehicleType);
    }
}
