using Waybill.AcceptanceTests.Contract;

namespace Waybill.AcceptanceTests.Support;

/// <summary>
/// Requests built on the seed data, which is the same in every stage: pickup slots from 4 January 2027,
/// postal code 10000 in delivery area 11, and a payment provider that declines amounts above 500 EUR.
/// </summary>
public static class TestData
{
    public static readonly DateOnly FirstPickupDate = new(2027, 1, 4);

    public const string SenderPostalCode = "10000";

    /// <summary>A courier of area 11, which serves <see cref="SenderPostalCode"/>.</summary>
    public const string Courier = "C11-1";

    /// <summary>Area 1, used by no other test, so that its slots' availability can be checked.</summary>
    public const string IsolatedPostalCode = "20000";

    public static Party Sender { get; } =
        new(
            "Ana Horvat",
            "ana.horvat@example.com",
            "+385911111111",
            new Address("Ilica 1", "Zagreb", SenderPostalCode, "HR")
        );

    public static Party Recipient { get; } =
        new(
            "Ivo Ivić",
            "ivo.ivic@example.com",
            "+385922222222",
            new Address("Riva 2", "Split", "21000", "HR")
        );

    public static Party RecipientAbroad { get; } =
        new(
            "Eva Schmidt",
            "eva.schmidt@example.com",
            "+4915111111111",
            new Address("Unter den Linden 1", "Berlin", "10117", "DE")
        );

    public static Parcel SmallParcel { get; } = new(2m, 30, 20, 10);

    public static Parcel HeavyParcel { get; } = new(30m, 80, 60, 50);

    public static BookShipmentRequest Booking(Guid pickupSlotId) =>
        new(Sender, Recipient, [SmallParcel], ServiceLevel.Standard, pickupSlotId);

    public static BookShipmentRequest Booking(Guid pickupSlotId, Party sender) =>
        Booking(pickupSlotId) with
        {
            Sender = sender,
        };

    /// <summary>11 heavy parcels by express abroad: 542.08 EUR, above the provider's limit.</summary>
    public static BookShipmentRequest DeclinedBooking(Guid pickupSlotId) =>
        new(
            Sender,
            RecipientAbroad,
            [.. Enumerable.Repeat(HeavyParcel, 11)],
            ServiceLevel.Express,
            pickupSlotId
        );
}
