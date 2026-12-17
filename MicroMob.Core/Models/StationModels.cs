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

public record UpdateStationRequest(
    string Name,
    AddressRequest Address,
    int TotalCapacity,
    bool Is24Hours,
    TimeOnly? OpeningTime,
    TimeOnly? ClosingTime,
    string? ReferencePoint);

public record UpdateStationStatusRequest(StationStatus Status);

public record StationResponse(
    long Id,
    long UserId,
    string Name,
    AddressResponse Address,
    string? ReferencePoint,
    int TotalCapacity,
    int RegisteredSpacesCount,
    int AvailableSpacesCount,
    bool Is24Hours,
    TimeOnly? OpeningTime,
    TimeOnly? ClosingTime,
    StationStatus Status,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    string? OperatorName = null);
