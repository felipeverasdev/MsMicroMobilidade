using MicroMob.Core.Domain.Enums;

namespace MicroMob.Core.Models;

public record UpdateSpaceRequest(
    string Code,
    SpaceType SpaceType,
    VehicleType? AllowedVehicleType,
    bool HasChargingPoint);
