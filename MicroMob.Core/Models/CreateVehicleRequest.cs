using MicroMob.Core.Domain.Enums;

namespace MicroMob.Core.Models;

public record CreateVehicleRequest(
    VehicleType Category,
    string Model,
    string SerialCode,
    bool IsElectric,
    int? BatteryLevel);
