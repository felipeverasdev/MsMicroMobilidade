using MicroMob.Core.Domain.Enums;

namespace MicroMob.Core.Models;

public record CreateStationRequest(
    long UserId,
    string Name,
    AddressRequest Address,
    int TotalCapacity,
    bool Is24Hours,
    TimeOnly? OpeningTime,
    TimeOnly? ClosingTime,
    StationStatus Status,
    string? ReferencePoint);
