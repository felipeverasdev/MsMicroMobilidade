using MicroMob.Core.Domain.Enums;

namespace MicroMob.Core.Models;

public record UpdateStationStatusRequest(
    StationStatus Status
);
