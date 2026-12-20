using Waybill.Application.Tests.Support;
using Waybill.Billing.Contracts;
using Waybill.Delivery.Contracts;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;

namespace Waybill.Application.Tests.Shipments;

/// <summary>What the saga sends next for each answer, and when the booking ends.</summary>
public sealed class BookingSagaTests
{
    private static readonly StartBooking Booking = new(
        ShipmentId.New(TestData.Now),
        TrackingNumber.New(),
        PickupSlotId.New(TestData.Now),
        Money.Eur(6.00m),
        PostalCode.From("21000")
    );

    private readonly BookingSaga _saga = BookingSaga.Start(Booking).Item1;

    [Fact]
    public void A_booking_starts_with_the_payment()
    {
        var (saga, authorizePayment) = BookingSaga.Start(Booking);

        saga.Id.Should().Be(Booking.ShipmentId);
        saga.IsCompleted().Should().BeFalse();
        authorizePayment.Should().Be(new AuthorizePayment(Booking.ShipmentId, Booking.Price));
    }

    [Fact]
    public void An_authorised_payment_is_followed_by_the_pickup()
    {
        var schedulePickup = _saga.Handle(new PaymentAuthorized(Booking.ShipmentId));

        schedulePickup
            .Should()
            .Be(
                new SchedulePickup(
                    Booking.ShipmentId,
                    Booking.TrackingNumber,
                    Booking.PickupSlotId,
                    Booking.DeliveryPostalCode
                )
            );
        _saga.IsCompleted().Should().BeFalse();
    }

    [Fact]
    public void A_refused_payment_rejects_the_shipment_and_ends_the_booking()
    {
        var rejectShipment = _saga.Handle(new PaymentRefused(Booking.ShipmentId, "Card expired"));

        rejectShipment.Should().Be(new RejectShipment(Booking.ShipmentId, "Card expired"));
        _saga.IsCompleted().Should().BeTrue();
    }

    [Fact]
    public void A_scheduled_pickup_confirms_the_shipment_and_ends_the_booking()
    {
        var confirmShipment = _saga.Handle(new PickupScheduled(Booking.ShipmentId));

        confirmShipment.Should().Be(new ConfirmShipment(Booking.ShipmentId));
        _saga.IsCompleted().Should().BeTrue();
    }

    [Fact]
    public void A_refused_pickup_voids_the_payment_rejects_the_shipment_and_ends_the_booking()
    {
        var (voidPayment, rejectShipment) = _saga.Handle(
            new PickupRefused(Booking.ShipmentId, "Full")
        );

        voidPayment.Should().Be(new VoidPayment(Booking.ShipmentId));
        rejectShipment.Should().Be(new RejectShipment(Booking.ShipmentId, "Full"));
        _saga.IsCompleted().Should().BeTrue();
    }
}
