using MicroMob.Core.Domain.Enums;

namespace MicroMob.Core.Models;

public record CreateSpaceRequest(
    long StationId,
    string Code,
    SpaceType SpaceType,
    VehicleType? AllowedVehicleType,
    bool HasChargingPoint);

public record UpdateSpaceRequest(
    string Code,
    SpaceType SpaceType,
    VehicleType? AllowedVehicleType,
    bool HasChargingPoint);

public record OccupySpaceRequest(long VehicleId);

public record SpaceResponse(
    long Id,
    long StationId,
    string Code,
    SpaceType SpaceType,
    VehicleType? AllowedVehicleType,
    bool HasChargingPoint,
    bool IsOccupied,
    long? ParkedVehicleId,
    VehicleSummaryResponse? ParkedVehicle,
    DateTime CreatedAt,
    DateTime UpdatedAt);
