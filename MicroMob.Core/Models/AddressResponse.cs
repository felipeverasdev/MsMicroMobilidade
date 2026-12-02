namespace MicroMob.Core.Models;

public record AddressResponse(
    string Street,
    string Number,
    string Neighborhood,
    string City,
    string State,
    string ZipCode,
    string? Complement);