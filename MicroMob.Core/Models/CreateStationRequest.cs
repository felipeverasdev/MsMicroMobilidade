namespace MicroMob.Core.Models;

public record AddressRequest(
    string Street,
    string Number,
    string Neighborhood,
    string City,
    string State,
    string ZipCode,
    string? Complement = null);

public record CreateStationRequest(
    string Name,
    AddressRequest Address,
    int TotalCapacity,
    bool Is24Hours,
    TimeOnly? OpeningTime,
    TimeOnly? ClosingTime,
    string? ReferencePoint);
