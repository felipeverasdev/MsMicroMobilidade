using MicroMob.Core.Domain.Enums;

namespace MicroMob.Core.Models;

public record CreateSpaceRequest(
    long StationId,
    string Code,
    VehicleType AllowedVehicleType,
    bool HasChargingPoint
    );
