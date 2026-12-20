using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;
using Waybill.Shipments.Domain;

namespace Waybill.Infrastructure.Tests.Support;

internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2027, 1, 3, 9, 0, 0, TimeSpan.Zero);

    public static Party Sender { get; } =
        new(
            "Ana Horvat",
            "ana.horvat@example.com",
            "+385911111111",
            new Address("Ilica 1", "Zagreb", PostalCode.From("10000"), CountryCode.From("HR"))
        );

    public static Party Recipient { get; } =
        new(
            "Ivo Ivić",
            "ivo.ivic@example.com",
            "+385922222222",
            new Address("Riva 2", "Split", PostalCode.From("21000"), CountryCode.From("HR"))
        );

    public static LockerId Locker { get; } = LockerId.From("L02-1");

    public static DeliveryArea SenderArea { get; } = DeliveryArea.For(Sender.Address.PostalCode);

    public static Parcel ParcelOf(decimal weightKg) =>
        Parcel.Create(weightKg, 30, 20, 10) switch
        {
            Parcel parcel => parcel,
            RuleViolation violation => throw new InvalidOperationException(violation.Reason),
        };

    public static BookShipmentCommand BookingIn(PickupSlotId slotId) =>
        new()
        {
            Sender = Sender,
            Recipient = Recipient,
            Parcels = [ParcelOf(2m), ParcelOf(12.5m)],
            ServiceLevel = ServiceLevel.Express,
            PickupSlotId = slotId,
        };

    public static Shipment ShipmentWithTwoParcels(LockerId? lockerId = null) =>
        Shipment.Create(
            TrackingNumber.New(),
            Sender,
            Recipient,
            [ParcelOf(2m), ParcelOf(12.5m)],
            ServiceLevel.Express,
            Money.Eur(43.20m),
            Now,
            lockerId
        );
}
