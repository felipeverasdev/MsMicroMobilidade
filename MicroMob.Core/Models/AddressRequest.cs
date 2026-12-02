namespace MicroMob.Core.Models;

public record AddressRequest(
    string Street,
    string Number,
    string Neighborhood,
    string City,
    string State,
    string ZipCode,
    string? Complement);