using Waybill.Application.Tests.Support;
using Waybill.Billing.Application;
using Waybill.Billing.Domain;
using Waybill.BuildingBlocks.Application.Providers;
using Waybill.Delivery.Application;
using Waybill.Delivery.Domain;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;
using Waybill.Shipments.Domain;
using Waybill.Shipments.Domain.Events;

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
        shipment.Price.Should().Be(Money.Eur(6.00m), "2 kg, Standard, Regional costs 5.00 × 1.20");
        shipment.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<ShipmentConfirmed>();
        _scenario.Shipments.All.Should().ContainSingle().Which.Should().BeSameAs(shipment);
        _scenario
            .Payments.All.Should()
            .ContainSingle()
            .Which.Status.Should()
            .Be(PaymentStatus.Authorized);
        _scenario.PickupSlots.ReservedIn(slot.Id).Should().Be(1);
        _scenario.DeliveryUnitOfWork.Commits.Should().Be(1);
        _scenario.ShipmentsUnitOfWork.Saves.Should().Be(1);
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
        _scenario.ShipmentsUnitOfWork.Saves.Should().Be(1);
        _scenario.DeliveryUnitOfWork.Commits.Should().Be(0);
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
        _scenario.ShipmentsUnitOfWork.Saves.Should().Be(1);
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
        _scenario.DeliveryUnitOfWork.Rollbacks.Should().Be(1);
        _scenario.DeliveryUnitOfWork.Commits.Should().Be(0);
        _scenario
            .ShipmentsUnitOfWork.Saves.Should()
            .Be(1, "the rejection is saved after Delivery refused");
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
    public async Task A_booking_that_fails_to_save_releases_the_pickup_and_the_authorisation_and_fails()
    {
        var slot = _scenario.OpenSlot();
        _scenario.ShipmentsUnitOfWork.NextSaveFailure = new InvalidOperationException(
            "The database is down."
        );

        var act = () => BookAsync(Scenario.BookingIn(slot));

        await act.Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("The database is down.");
        _scenario
            .DeliveryJobs.All.Should()
            .ContainSingle()
            .Which.Status.Should()
            .Be(DeliveryStatus.Cancelled);
        _scenario.PickupSlots.ReservedIn(slot.Id).Should().Be(0);
        _scenario
            .Payments.All.Should()
            .ContainSingle()
            .Which.Status.Should()
            .Be(PaymentStatus.Voided);
        _scenario.PaymentProvider.Calls.Should().Equal("authorize 6.00", "void AUTH-1");
    }

    [Fact]
    public async Task A_booking_cancelled_at_the_save_still_releases_the_pickup_and_the_authorisation()
    {
        var slot = _scenario.OpenSlot();
        _scenario.ShipmentsUnitOfWork.NextSaveFailure = new OperationCanceledException();

        var act = () => BookAsync(Scenario.BookingIn(slot));

        await act.Should().ThrowAsync<OperationCanceledException>();
        _scenario.PickupSlots.ReservedIn(slot.Id).Should().Be(0);
        _scenario.Payments.All.Single().Status.Should().Be(PaymentStatus.Voided);
    }

    [Fact]
    public async Task A_pickup_that_fails_to_save_voids_the_authorisation_and_fails()
    {
        var slot = _scenario.OpenSlot();
        _scenario.DeliveryUnitOfWork.NextCommitFailure = new InvalidOperationException(
            "The database is down."
        );

        var act = () => BookAsync(Scenario.BookingIn(slot));

        await act.Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("The database is down.");
        _scenario.Payments.All.Single().Status.Should().Be(PaymentStatus.Voided);
        _scenario.ShipmentsUnitOfWork.Saves.Should().Be(0, "the shipment is never saved");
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
        _scenario.ShipmentsUnitOfWork.Saves.Should().Be(0);
        _scenario.DeliveryUnitOfWork.Commits.Should().Be(0);
    }
}
