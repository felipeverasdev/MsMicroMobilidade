using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;

namespace MicroMob.Core.Services;

public class CreateStationService
{
    private readonly IStationRepository _repository;

    public CreateStationService(IStationRepository repository)
    {
        _repository = repository;
    }

    public async Task<StationResponse> ExecuteAsync(CreateStationRequest request)
    {
        var normalizedName = request.Name?.Trim() ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(normalizedName) && await _repository.ExistsByNameAsync(normalizedName))
            throw new StationException($"Já existe uma estação com o nome '{normalizedName}'.", nameof(request.Name));

        var station = request.ToDomain();

        await _repository.AddAsync(station);

        return station.ToResponse();
    }
}
