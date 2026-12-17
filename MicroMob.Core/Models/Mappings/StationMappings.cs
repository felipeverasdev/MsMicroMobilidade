using MicroMob.Core.Domain.Entities;
using MicroMob.Core.Models.Exceptions;

namespace MicroMob.Core.Models.Mappings;

public static class StationMappings
{
    public static Station ToDomain(this CreateStationRequest request)
    {
        if (request.Address is null)
            throw new StationException("O endereço da estação é obrigatório.", nameof(request.Address));

        return new Station(
            request.UserId,
            request.Name,
            request.Address.ToDomain(),
            request.TotalCapacity,
            request.Is24Hours,
            request.OpeningTime,
            request.ClosingTime,
            request.Status,
            request.ReferencePoint);
    }

    public static StationResponse ToResponse(this Station station)
        => new StationResponse(
            station.Id,
            station.UserId,
            station.Name,
            station.Address.ToResponse(),
            station.ReferencePoint,
            station.TotalCapacity,
            station.RegisteredSpacesCount,
            station.AvailableSpacesCount,
            station.Is24Hours,
            station.OpeningTime,
            station.ClosingTime,
            station.Status,
            station.CreatedAt,
            station.UpdatedAt,
            station.User?.FullName);
}
