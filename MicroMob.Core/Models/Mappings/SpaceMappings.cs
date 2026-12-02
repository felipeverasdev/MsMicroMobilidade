using MicroMob.Core.Domain.Entities;

namespace MicroMob.Core.Models.Mappings;

public static class SpaceMappings
{
    public static SpaceResponse ToResponse(this Space space)
        => new SpaceResponse(
            space.Id,
            space.StationId,
            space.Code,
            space.AllowedVehicleType,
            space.HasChargingPoint,
            space.IsOccupied,
            space.CurrentVehicleType,
            space.CreatedAt,
            space.UpdatedAt);
}
