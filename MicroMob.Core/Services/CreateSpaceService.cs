using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Models.Mappings;

namespace MicroMob.Core.Services;

public class CreateSpaceService
{
    private readonly ISpaceRepository _spaceRepository;
    private readonly IStationRepository _stationRepository;

    public CreateSpaceService(ISpaceRepository spaceRepository, IStationRepository stationRepository)
    {
        _spaceRepository = spaceRepository;
        _stationRepository = stationRepository;
    }

    public async Task<SpaceResponse> ExecuteAsync(CreateSpaceRequest request)
    {
        var normalizedCode = request.Code?.Trim().ToUpperInvariant() ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(normalizedCode) && await _spaceRepository.ExistsByCodeAsync(normalizedCode))
            throw new SpaceException($"Já existe uma vaga cadastrada com o código '{normalizedCode}'.", nameof(request.Code));

        var station = await _stationRepository.GetByIdWithSpacesAsync(request.StationId);

        if (station is null)
            throw new SpaceException($"Não foi possível encontrar a estação com o ID '{request.StationId}'.", nameof(request.StationId));

        var space = new Space(request.StationId, normalizedCode, request.AllowedVehicleType, request.HasChargingPoint);

        station.AddSpace(space);

        await _spaceRepository.AddAsync(space);

        return space.ToResponse();
    }
}
