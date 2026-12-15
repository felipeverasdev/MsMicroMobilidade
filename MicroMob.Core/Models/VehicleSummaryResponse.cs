using MicroMob.Core.Domain.Enums;

namespace MicroMob.Core.Models;

public record VehicleSummaryResponse(
    long Id,
    VehicleType Category,
    string Model,
    string SerialCode,
    bool IsElectric,
    int? BatteryLevel,
    VehicleStatus Status);
