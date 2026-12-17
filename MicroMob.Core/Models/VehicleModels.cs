using MicroMob.Core.Domain.Enums;

namespace MicroMob.Core.Models;

public record CreateVehicleRequest(
    VehicleType Category,
    string Model,
    string SerialCode,
    bool IsElectric,
    int? BatteryLevel);

public record UpdateVehicleRequest(
    VehicleType Category,
    string Model,
    string SerialCode,
    bool IsElectric,
    int? BatteryLevel);

public record UpdateVehicleStatusRequest(VehicleStatus Status);

public record VehicleResponse(
    long Id,
    VehicleType Category,
    string Model,
    string SerialCode,
    bool IsElectric,
    int? BatteryLevel,
    VehicleStatus Status,
    long? CurrentSpaceId,
    string? CurrentSpaceCode,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    long? CurrentUserId = null);

public record VehicleSummaryResponse(
    long Id,
    VehicleType Category,
    string Model,
    string SerialCode,
    bool IsElectric,
    int? BatteryLevel,
    VehicleStatus Status);
