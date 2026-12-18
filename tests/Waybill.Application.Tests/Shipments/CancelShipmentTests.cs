using Waybill.Application.Tests.Support;
using Waybill.Delivery.Domain;
using Waybill.SharedKernel;
using Waybill.Shipments.Domain;
using Waybill.Shipments.Domain.Events;

namespace Waybill.Application.Tests.Shipments;

public sealed class CancelShipmentTests
{
    private readonly Scenario _scenario = new();

    [Fact]
    public async Task Cancelling_cancels_the_shipment_and_its_delivery_and_releases_the_slot()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();
        var deliveryJob = _scenario.DeliveryJobs.All.Single();

        var cancelled = (await CancelAsync(shipment.Id)).ShouldSucceed();

        cancelled.Status.Should().Be(ShipmentStatus.Cancelled);
        cancelled
            .DomainEvents.Should()
            .ContainSingle()
            .Which.Should()
            .BeOfType<ShipmentCancelled>();
        deliveryJob.Status.Should().Be(DeliveryStatus.Cancelled);
        _scenario.PickupSlots.ReservedIn(deliveryJob.PickupSlotId).Should().Be(0);
        _scenario.DeliveryUnitOfWork.Commits.Should().Be(1);
        _scenario.ShipmentsUnitOfWork.Saves.Should().Be(1);
    }

    [Fact]
    public async Task The_payment_is_left_to_the_cancellation_handler()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();

        (await CancelAsync(shipment.Id)).ShouldSucceed();

        _scenario.PaymentProvider.Calls.Should().BeEmpty();
    }

    [Fact]
    public async Task An_unknown_shipment_is_not_found() =>
        (await CancelAsync(ShipmentId.New(TestData.Now))).ShouldBeNotFound();

    [Fact]
    public async Task A_shipment_that_has_been_picked_up_cannot_be_cancelled()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();
        var deliveryJob = _scenario.DeliveryJobs.All.Single();
        shipment.MarkPickedUp(TestData.Now);

        (await CancelAsync(shipment.Id)).ShouldBeRefused();

        deliveryJob.Status.Should().Be(DeliveryStatus.AwaitingPickup);
        _scenario.PickupSlots.ReservedIn(deliveryJob.PickupSlotId).Should().Be(1);
        _scenario.DeliveryUnitOfWork.Commits.Should().Be(0, "Delivery is not asked");
    }

    [Fact]
    public async Task A_delivery_that_has_started_refuses_the_cancellation_and_nothing_is_saved()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();
        var deliveryJob = _scenario.DeliveryJobs.All.Single();
        deliveryJob.ConfirmPickup(deliveryJob.AssignedCourier, TestData.Now).ShouldSucceed();

        (await CancelAsync(shipment.Id)).ShouldBeRefused();

        _scenario.DeliveryUnitOfWork.Rollbacks.Should().Be(1);
        _scenario.ShipmentsUnitOfWork.Saves.Should().Be(0);
        _scenario.PickupSlots.ReservedIn(deliveryJob.PickupSlotId).Should().Be(1);
    }

    [Fact]
    public async Task A_cancellation_that_only_delivery_saved_goes_through_when_it_is_repeated()
    {
        var confirmed = await _scenario.ConfirmedShipmentAsync();
        var deliveryJob = _scenario.DeliveryJobs.All.Single();
        deliveryJob.Cancel(TestData.Now).ShouldSucceed();
        var reserved = _scenario.PickupSlots.ReservedIn(deliveryJob.PickupSlotId);

        var cancelled = (await CancelAsync(confirmed.Id)).ShouldSucceed();

        cancelled.Status.Should().Be(ShipmentStatus.Cancelled);
        _scenario
            .PickupSlots.ReservedIn(deliveryJob.PickupSlotId)
            .Should()
            .Be(reserved, "the pickup was given back the first time");
    }

    private Task<CommandResult<Shipment>> CancelAsync(ShipmentId shipmentId) =>
        _scenario.CancelShipment().ExecuteAsync(shipmentId, CancellationToken.None);
}
