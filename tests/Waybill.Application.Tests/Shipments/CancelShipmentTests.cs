using Waybill.Application.Common;
using Waybill.Application.Tests.Support;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery;
using Waybill.Domain.Shipments;
using Waybill.Domain.Shipments.Events;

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
        _scenario
            .UnitOfWork.Commits.Should()
            .Be(2, "one for the booking, one for the cancellation");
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
    }

    [Fact]
    public async Task A_delivery_that_has_started_rolls_the_cancellation_back()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();
        var deliveryJob = _scenario.DeliveryJobs.All.Single();
        deliveryJob.ConfirmPickup(deliveryJob.AssignedCourier, TestData.Now).ShouldSucceed();

        (await CancelAsync(shipment.Id)).ShouldBeRefused();

        _scenario.UnitOfWork.Rollbacks.Should().Be(1);
        _scenario.PickupSlots.ReservedIn(deliveryJob.PickupSlotId).Should().Be(1);
    }

    private Task<CommandResult<Shipment>> CancelAsync(ShipmentId shipmentId) =>
        _scenario.CancelShipment().ExecuteAsync(shipmentId, CancellationToken.None);
}
