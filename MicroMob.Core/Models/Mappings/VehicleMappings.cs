using MicroMob.Core.Domain.Entities;

namespace MicroMob.Core.Models.Mappings;

public static class VehicleMappings
{
    public static VehicleSummaryResponse ToSummaryResponse(this Vehicle vehicle)
        => new VehicleSummaryResponse(
            vehicle.Id,
            vehicle.Category,
            vehicle.Model,
            vehicle.SerialCode,
            vehicle.IsElectric,
            vehicle.BatteryLevel,
            vehicle.Status);

    public static VehicleResponse ToResponse(this Vehicle vehicle)
        => new VehicleResponse(
            vehicle.Id,
            vehicle.Category,
            vehicle.Model,
            vehicle.SerialCode,
            vehicle.IsElectric,
            vehicle.BatteryLevel,
            vehicle.Status,
            vehicle.CurrentSpace?.Id,
            vehicle.CurrentSpace?.Code,
            vehicle.CreatedAt,
            vehicle.UpdatedAt,
            vehicle.CurrentUserId);
}
