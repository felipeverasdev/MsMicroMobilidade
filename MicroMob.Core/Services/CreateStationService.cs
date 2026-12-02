using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Domain.Enums;
using MicroMob.Core.Domain.ValueObjects;
using MicroMob.Core.Interfaces;
using MicroMob.Core.Models;
using MicroMob.Core.Models.Exceptions;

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
        if (await _repository.ExistsByNameAsync(request.Name.Trim()))
            throw new StationException($"Já existe uma estação com o nome '{request.Name}'.", nameof(request.Name));

        var address = Address.Create(request.Address.Street, request.Address.Number, request.Address.Neighborhood, request.Address.City, request.Address.State, request.Address.ZipCode, request.Address.Complement);
        var station = new Station(request.Name, address, request.TotalCapacity, request.Is24Hours, request.OpeningTime, request.ClosingTime, StationStatus.Active, request.ReferencePoint);
        await _repository.AddAsync(station);

        return new StationResponse(station.Id, station.Name, station.StationAddress.ToString(), station.ReferencePoint, station.TotalCapacity, station.RegisteredSpacesCount(), station.AvailableSpacesCount(), station.Is24Hours, station.OpeningTime, station.ClosingTime, station.Status, station.CreatedAt, station.UpdatedAt);
    }
}
