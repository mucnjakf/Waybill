using Waybill.SharedKernel;
using Waybill.Shipments.Api;

namespace Waybill.Services.Tests.Shipments;

internal static class TestData
{
    public static PartyDto Sender { get; } =
        new(
            "Ana Horvat",
            "ana.horvat@example.com",
            "+385911111111",
            new AddressDto("Ilica 1", "Zagreb", "10000", "HR")
        );

    public static PartyDto Recipient { get; } =
        new(
            "Ivo Ivić",
            "ivo.ivic@example.com",
            "+385922222222",
            new AddressDto("Riva 2", "Split", "21000", "HR")
        );

    public static BookShipmentRequest Booking(Guid pickupSlotId, decimal weightKg = 2m) =>
        new(
            Sender,
            Recipient,
            [new ParcelDto(weightKg, 30, 20, 10)],
            ServiceLevel.Standard,
            pickupSlotId
        );
}
