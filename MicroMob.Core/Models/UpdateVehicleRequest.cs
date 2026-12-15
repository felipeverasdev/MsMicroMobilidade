using MicroMob.Core.Domain.Enums;

namespace MicroMob.Core.Models;

public record UpdateVehicleRequest(
    VehicleType Category,
    string Model,
    string SerialCode,
    bool IsElectric,
    int? BatteryLevel);
