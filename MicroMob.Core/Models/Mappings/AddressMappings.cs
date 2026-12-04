using MicroMob.Core.Domain.ValueObjects;

namespace MicroMob.Core.Models.Mappings;

public static class AddressMappings
{
    public static Address ToDomain(this AddressRequest request)
            => Address.Create(request.Street, request.Number, request.Neighborhood, request.City, request.State, request.ZipCode, request.Complement);

    public static AddressResponse ToResponse(this Address address)
        => new AddressResponse(address.Street, address.Number, address.Neighborhood, address.City, address.State, address.ZipCode, address.Complement);

    public static AddressResponse ToMaskedResponse(this Address address)
        => new AddressResponse(
            address.MaskedStreet,
            address.MaskedNumber,
            address.MaskedNeighborhood,
            address.City,
            address.State,
            address.MaskedZipCode,
            address.MaskedComplement);
}
