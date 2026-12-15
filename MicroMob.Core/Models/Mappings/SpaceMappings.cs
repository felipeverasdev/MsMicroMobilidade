using MicroMob.Core.Domain.Entities;

namespace MicroMob.Core.Models.Mappings;

public static class SpaceMappings
{
    public static SpaceResponse ToResponse(this Space space)
        => new SpaceResponse(
            space.Id,
            space.StationId,
            space.Code,
            space.SpaceType,
            space.AllowedVehicleType,
            space.HasChargingPoint,
            space.IsOccupied,
            space.ParkedVehicleId,
            space.ParkedVehicle?.ToSummaryResponse(),
            space.CreatedAt,
            space.UpdatedAt);
}
