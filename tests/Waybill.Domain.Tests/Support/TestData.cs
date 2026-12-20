using Waybill.Domain.Common;
using Waybill.Domain.Delivery;
using Waybill.Domain.Shipments;

namespace Waybill.Domain.Tests.Support;

/// <summary>Valid domain objects for tests, so that each test only spells out what it is about.</summary>
internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    public static Address AddressIn(string postalCode, string country = "HR") =>
        new("Ilica 1", "Zagreb", PostalCode.From(postalCode), CountryCode.From(country));

    public static Party PartyIn(string postalCode, string name = "Ana Horvat") =>
        new(name, "ana.horvat@example.com", "+385911234567", AddressIn(postalCode));

    public static Parcel ParcelOf(decimal weightKg) =>
        Parcel.Create(weightKg, 30, 20, 10).ShouldSucceed();

    public static Shipment PendingShipment() =>
        Shipment.Create(
            TrackingNumber.New(),
            PartyIn("10000"),
            PartyIn("21000", "Ivo Ivić"),
            [ParcelOf(2m)],
            ServiceLevel.Standard,
            Money.Eur(6.00m),
            Now
        );

    public static Shipment ConfirmedShipment()
    {
        var shipment = PendingShipment();
        shipment.Confirm(Now);
        shipment.ClearDomainEvents();
        return shipment;
    }

    public static DeliveryJob ScheduledDeliveryJob(LockerId? lockerId = null)
    {
        var area = DeliveryArea.For(PostalCode.From("10000"));
        var slot = PickupSlot.Open(area, new DateOnly(2026, 12, 2), new TimeOnly(8, 0), 10, Now);
        return DeliveryJob.Schedule(
            ShipmentId.New(Now),
            TrackingNumber.New(),
            slot,
            CourierId.For(area, 0),
            Now,
            lockerId
        );
    }

    public static DeliveryJob PickedUpDeliveryJob(LockerId? lockerId = null)
    {
        var job = ScheduledDeliveryJob(lockerId);
        job.ConfirmPickup(job.AssignedCourier, Now).ShouldSucceed();
        job.ClearDomainEvents();
        return job;
    }
}
