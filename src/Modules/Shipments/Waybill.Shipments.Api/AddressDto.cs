using Waybill.BuildingBlocks.Api;
using Waybill.SharedKernel;

namespace Waybill.Shipments.Api;

public sealed record AddressDto(string Street, string City, string PostalCode, string Country)
{
    public static AddressDto From(Address address) =>
        new(address.Street, address.City, address.PostalCode.Value, address.Country.Value);

    internal Address? ToAddress(string field, RequestErrors errors)
    {
        var street = errors.Text($"{field}.street", Street);
        var city = errors.Text($"{field}.city", City);
        var postalCode = errors.Valid(
            $"{field}.postalCode",
            SharedKernel.PostalCode.Create(PostalCode)
        );
        var country = errors.Valid($"{field}.country", CountryCode.Create(Country));
        return (street, city, postalCode, country) is ({ } s, { } c, { } p, { } k)
            ? new Address(s, c, p, k)
            : null;
    }
}
