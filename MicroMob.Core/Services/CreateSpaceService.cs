using MicroMob.Core.Models;
using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Models.Exceptions;
using MicroMob.Core.Interfaces;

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
        var normalizedCode = request.Code?.Trim().ToUpper() ?? string.Empty;

        if (await _spaceRepository.ExistsByCodeAsync(normalizedCode))
        {
            throw new SpaceException($"Já existe uma vaga cadastrada com o código '{normalizedCode}'.");
        }

        var station = await _stationRepository.GetByIdWithSpacesAsync(request.StationId);

        if (station == null)
        {
            throw new SpaceException($"Não foi possível encontrar a estação com o ID '{request.StationId}'.");
        }

        var parkingSpace = new Space(request.StationId, normalizedCode, request.AllowedVehicleType, request.HasChargingPoint);

        station.AddSpace(parkingSpace);

        await _spaceRepository.AddAsync(parkingSpace);

        return new SpaceResponse(parkingSpace.Id, parkingSpace.StationId, parkingSpace.Code, parkingSpace.AllowedVehicleType, parkingSpace.HasChargingPoint, parkingSpace.IsOccupied, null);
    }
}
