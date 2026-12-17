using MicroMob.Core.Domain.Enums;

namespace MicroMob.Core.Models;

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
