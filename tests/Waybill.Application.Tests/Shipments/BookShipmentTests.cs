using Waybill.Application.Billing;
using Waybill.Application.Common.Providers;
using Waybill.Application.Delivery;
using Waybill.Application.Shipments;
using Waybill.Application.Tests.Support;
using Waybill.Domain.Billing;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery;
using Waybill.Domain.Shipments;
using Waybill.Domain.Shipments.Events;
using Waybill.Pricing.Contracts;

namespace Waybill.Application.Tests.Shipments;

public sealed class BookShipmentTests
{
    private readonly Scenario _scenario = new();

    [Fact]
    public async Task A_booking_with_an_authorised_payment_and_a_free_slot_is_confirmed()
    {
        var slot = _scenario.OpenSlot();

        var shipment = (await BookAsync(Scenario.BookingIn(slot))).ShouldSucceed();

        shipment.Status.Should().Be(ShipmentStatus.Confirmed);
        shipment.ConfirmedAt.Should().Be(TestData.Now);
        shipment.Price.Should().Be(Money.Eur(6.00m), "that is what Pricing quoted");
        shipment.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<ShipmentConfirmed>();
        _scenario.Shipments.All.Should().ContainSingle().Which.Should().BeSameAs(shipment);
        _scenario
            .Payments.All.Should()
            .ContainSingle()
            .Which.Status.Should()
            .Be(PaymentStatus.Authorized);
        _scenario.PickupSlots.ReservedIn(slot.Id).Should().Be(1);
        _scenario.UnitOfWork.Commits.Should().Be(1);
        _scenario.UnitOfWork.Saves.Should().Be(0);
    }

    [Fact]
    public async Task The_delivery_job_is_scheduled_in_the_slot_with_the_courier_for_the_reservation()
    {
        var slot = _scenario.OpenSlot(reserved: 4);

        var shipment = (await BookAsync(Scenario.BookingIn(slot))).ShouldSucceed();

        var deliveryJob = _scenario.DeliveryJobs.All.Should().ContainSingle().Subject;
        deliveryJob.ShipmentId.Should().Be(shipment.Id);
        deliveryJob.TrackingNumber.Should().Be(shipment.TrackingNumber);
        deliveryJob.PickupSlotId.Should().Be(slot.Id);
        deliveryJob.AssignedCourier.Should().Be(CourierId.For(slot.Area, 5));
    }

    [Fact]
    public async Task A_declined_payment_rejects_the_shipment_with_the_reason_and_records_the_decline()
    {
        var slot = _scenario.OpenSlot();
        _scenario.PaymentProvider.NextAuthorization = new AuthorizationDeclined("Card expired");

        var shipment = (await BookAsync(Scenario.BookingIn(slot))).ShouldSucceed();

        shipment.Status.Should().Be(ShipmentStatus.Rejected);
        shipment.RejectionReason.Should().Be("Card expired");
        shipment.RejectedAt.Should().Be(TestData.Now);
        _scenario
            .Payments.All.Should()
            .ContainSingle()
            .Which.Status.Should()
            .Be(PaymentStatus.Declined);
        _scenario.PickupSlots.ReservedIn(slot.Id).Should().Be(0);
        _scenario.DeliveryJobs.All.Should().BeEmpty();
        _scenario.UnitOfWork.Saves.Should().Be(1);
        _scenario.UnitOfWork.Commits.Should().Be(0);
    }

    [Fact]
    public async Task An_unavailable_payment_provider_rejects_the_shipment_without_a_payment()
    {
        var slot = _scenario.OpenSlot();
        _scenario.PaymentProvider.NextAuthorization = new ProviderFailure("Timed out");

        var shipment = (await BookAsync(Scenario.BookingIn(slot))).ShouldSucceed();

        shipment.Status.Should().Be(ShipmentStatus.Rejected);
        shipment.RejectionReason.Should().Be(PaymentAuthorizer.ProviderUnavailable);
        _scenario.Payments.All.Should().BeEmpty();
        _scenario.PickupSlots.ReservedIn(slot.Id).Should().Be(0);
        _scenario.UnitOfWork.Saves.Should().Be(1);
    }

    [Fact]
    public async Task A_full_slot_rolls_back_voids_the_authorisation_and_rejects_the_shipment()
    {
        var slot = _scenario.OpenSlot(capacity: 3, reserved: 3);

        var shipment = (await BookAsync(Scenario.BookingIn(slot))).ShouldSucceed();

        shipment.Status.Should().Be(ShipmentStatus.Rejected);
        shipment.RejectionReason.Should().Be(PickupScheduler.SlotFullReason);
        _scenario
            .Payments.All.Should()
            .ContainSingle()
            .Which.Status.Should()
            .Be(PaymentStatus.Voided);
        _scenario.PaymentProvider.Calls.Should().Equal("authorize 6.00", "void AUTH-1");
        _scenario.DeliveryJobs.All.Should().BeEmpty();
        _scenario.UnitOfWork.Rollbacks.Should().Be(1);
        _scenario.UnitOfWork.Commits.Should().Be(0);
        _scenario.UnitOfWork.Saves.Should().Be(1, "the rejection is saved after the rollback");
    }

    [Fact]
    public async Task A_full_slot_still_rejects_the_shipment_when_the_void_fails()
    {
        var slot = _scenario.OpenSlot(capacity: 1, reserved: 1);
        _scenario.PaymentProvider.NextVoid = new ProviderFailure("Timed out");

        var shipment = (await BookAsync(Scenario.BookingIn(slot))).ShouldSucceed();

        shipment.Status.Should().Be(ShipmentStatus.Rejected);
        _scenario
            .Payments.All.Should()
            .ContainSingle()
            .Which.Status.Should()
            .Be(PaymentStatus.Authorized);
    }

    [Fact]
    public async Task Pricing_is_asked_for_the_route_the_service_level_and_the_parcels()
    {
        (await BookAsync(Scenario.BookingIn(_scenario.OpenSlot()))).ShouldSucceed();

        var parcel = TestData.ParcelOf(2m);
        _scenario
            .Pricing.Requests.Should()
            .ContainSingle()
            .Which.Should()
            .BeEquivalentTo(
                new QuoteShipment(
                    new RoutePoint(
                        TestData.Sender.Address.PostalCode.Value,
                        TestData.Sender.Address.Country.Value
                    ),
                    new RoutePoint(
                        TestData.Recipient.Address.PostalCode.Value,
                        TestData.Recipient.Address.Country.Value
                    ),
                    ServiceLevel.Standard,
                    [
                        new ParcelMeasurements(
                            parcel.WeightKg,
                            parcel.LengthCm,
                            parcel.WidthCm,
                            parcel.HeightCm
                        ),
                    ]
                )
            );
    }

    [Fact]
    public async Task A_shipment_pricing_refuses_is_refused_before_anything_happens()
    {
        _scenario.Pricing.Answer = () => new RuleViolation("No tariff covers the shipment.");

        (await BookAsync(Scenario.BookingIn(_scenario.OpenSlot())))
            .ShouldBeRefused()
            .Reason.Should()
            .Be("No tariff covers the shipment.");

        NothingHappened();
    }

    [Fact]
    public async Task An_unavailable_pricing_service_fails_the_booking_before_anything_happens()
    {
        var slot = _scenario.OpenSlot();
        _scenario.Pricing.Answer = () =>
            throw new PricingUnavailableException(new TimeoutException());

        var act = () => BookAsync(Scenario.BookingIn(slot));

        await act.Should().ThrowAsync<PricingUnavailableException>();
        NothingHappened();
        _scenario.PickupSlots.ReservedIn(slot.Id).Should().Be(0);
    }

    [Fact]
    public async Task An_unknown_pickup_slot_is_refused_before_anything_happens()
    {
        var unknownSlot = TestData.SlotIn(TestData.SenderArea);

        (await BookAsync(Scenario.BookingIn(unknownSlot))).ShouldBeRefused();

        NothingHappened();
    }

    [Fact]
    public async Task A_pickup_slot_in_another_area_is_refused_before_anything_happens()
    {
        var otherArea = DeliveryArea.From(TestData.SenderArea.Value % DeliveryArea.Count + 1);
        var slot = _scenario.PickupSlots.Add(TestData.SlotIn(otherArea));

        (await BookAsync(Scenario.BookingIn(slot))).ShouldBeRefused();

        NothingHappened();
    }

    private Task<Result<Shipment>> BookAsync(BookShipmentCommand command) =>
        _scenario.BookShipment().ExecuteAsync(command, CancellationToken.None);

    private void NothingHappened()
    {
        _scenario.Shipments.All.Should().BeEmpty();
        _scenario.Payments.All.Should().BeEmpty();
        _scenario.PaymentProvider.Calls.Should().BeEmpty();
        _scenario.UnitOfWork.Saves.Should().Be(0);
        _scenario.UnitOfWork.Commits.Should().Be(0);
    }
}
