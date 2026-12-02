using MicroMob.Core.Domain.Enums;

namespace MicroMob.Core.Models;

public record SpaceResponse(
    Guid Id,
    long StationId,
    string Code,
    VehicleType AllowedVehicleType,
    bool HasChargingPoint,
    bool IsOccupied,
    VehicleType? CurrentVehicleType,
    DateTime CreatedAt,
    DateTime UpdatedAt
);
