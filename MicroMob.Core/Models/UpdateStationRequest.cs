namespace MicroMob.Core.Models;

public record UpdateStationRequest(
    string Name,
    AddressRequest Address,
    int TotalCapacity,
    bool Is24Hours,
    TimeOnly? OpeningTime,
    TimeOnly? ClosingTime,
    string? ReferencePoint
);
