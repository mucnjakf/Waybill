using Waybill.Api.Common;
using Waybill.Api.Shipments;
using Waybill.Domain.Common;

namespace Waybill.Api.Tests.Support;

internal static class TestData
{
    public static readonly DateOnly FirstPickupDate = new(2027, 1, 4);

    public const string SenderPostalCode = "10000";

    public static PartyDto Sender { get; } =
        new(
            "Ana Horvat",
            "ana.horvat@example.com",
            "+385911111111",
            new AddressDto("Ilica 1", "Zagreb", SenderPostalCode, "HR")
        );

    public static PartyDto Recipient { get; } =
        new(
            "Ivo Ivić",
            "ivo.ivic@example.com",
            "+385922222222",
            new AddressDto("Riva 2", "Split", "21000", "HR")
        );

    public static BookShipmentRequest Booking(
        Guid pickupSlotId,
        decimal weightKg = 2m,
        ServiceLevel serviceLevel = ServiceLevel.Standard
    ) => new(Sender, Recipient, [new ParcelDto(weightKg, 30, 20, 10)], serviceLevel, pickupSlotId);
}
