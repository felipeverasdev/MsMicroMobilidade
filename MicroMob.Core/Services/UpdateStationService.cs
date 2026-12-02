using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;

namespace MicroMob.Core.Services;

public class UpdateStationService
{
    private readonly IStationRepository _repository;

    public UpdateStationService(IStationRepository repository)
    {
        _repository = repository;
    }

    public async Task<StationResponse?> ExecuteAsync(long id, UpdateStationRequest request)
    {
        var station = await _repository.GetByIdWithSpacesAsync(id);

        if (station is null)
            return null;

        var normalizedName = request.Name?.Trim() ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(normalizedName) && await _repository.ExistsByNameExcludingIdAsync(normalizedName, id))
            throw new StationException($"Já existe outra estação cadastrada com o nome '{normalizedName}'.", nameof(request.Name));

        if (request.Address is null)
            throw new StationException("O endereço da estação é obrigatório.", nameof(request.Address));

        station.UpdateDetails(
            request.Name ?? string.Empty,
            request.Address.ToDomain(),
            request.TotalCapacity,
            request.Is24Hours,
            request.OpeningTime,
            request.ClosingTime,
            request.ReferencePoint);

        await _repository.UpdateAsync(station);

        return station.ToResponse();
    }
}
