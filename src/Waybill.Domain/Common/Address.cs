namespace Waybill.Domain.Common;

/// <summary>A postal address. The postal code and the country are validated value objects.</summary>
public sealed record Address(
    string Street,
    string City,
    PostalCode PostalCode,
    CountryCode Country
);
