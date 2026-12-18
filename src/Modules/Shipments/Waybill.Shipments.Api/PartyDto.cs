using Waybill.BuildingBlocks.Api;
using Waybill.Shipments.Domain;

namespace Waybill.Shipments.Api;

public sealed record PartyDto(string Name, string Email, string Phone, AddressDto Address)
{
    public static PartyDto From(Party party) =>
        new(party.Name, party.Email, party.Phone, AddressDto.From(party.Address));

    internal Party? ToParty(string field, RequestErrors errors)
    {
        var name = errors.Text($"{field}.name", Name);
        var email = errors.Text($"{field}.email", Email);
        if (email is not null && !email.Contains('@', StringComparison.Ordinal))
        {
            errors.Add($"{field}.email", "An e-mail address contains '@'.");
            email = null;
        }

        var phone = errors.Text($"{field}.phone", Phone);
        var address = Address.ToAddress($"{field}.address", errors);
        return (name, email, phone, address) is ({ } n, { } e, { } p, { } a)
            ? new Party(n, e, p, a)
            : null;
    }
}
