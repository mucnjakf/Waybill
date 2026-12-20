using Waybill.Application.Tests.Support;
using Waybill.Delivery.Application;
using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;
using Waybill.SharedKernel;

namespace Waybill.Application.Tests.Delivery;

public sealed class SchedulePickupHandlerTests
{
    private static readonly ShipmentId Shipment = ShipmentId.New(TestData.Now);

    private static readonly TrackingNumber Tracking = TrackingNumber.New();

    private static readonly PostalCode Destination = PostalCode.From("21000");

    private readonly Scenario _scenario = new();

    [Fact]
    public async Task The_delivery_job_is_scheduled_in_the_slot_with_the_courier_for_the_reservation()
    {
        var slot = _scenario.OpenSlot(reserved: 4);

        (await HandleAsync(slot)).Should().Be(new PickupScheduled(Shipment));

        var deliveryJob = _scenario.DeliveryJobs.All.Should().ContainSingle().Subject;
        deliveryJob.ShipmentId.Should().Be(Shipment);
        deliveryJob.TrackingNumber.Should().Be(Tracking);
        deliveryJob.PickupSlotId.Should().Be(slot.Id);
        deliveryJob.DeliveryArea.Should().Be(DeliveryArea.For(Destination));
        deliveryJob.AssignedCourier.Should().Be(CourierId.For(slot.Area, 5));
        _scenario.PickupSlots.ReservedIn(slot.Id).Should().Be(5);
        _scenario.DeliveryUnitOfWork.Commits.Should().Be(1);
    }

    [Fact]
    public async Task A_full_slot_is_refused_and_rolled_back()
    {
        var slot = _scenario.OpenSlot(capacity: 3, reserved: 3);

        (await HandleAsync(slot))
            .Should()
            .Be(new PickupRefused(Shipment, PickupScheduler.SlotFullReason));

        _scenario.DeliveryJobs.All.Should().BeEmpty();
        _scenario.DeliveryUnitOfWork.Rollbacks.Should().Be(1);
        _scenario.DeliveryUnitOfWork.Commits.Should().Be(0);
    }

    [Fact]
    public async Task A_repeated_request_keeps_the_pickup_and_reserves_nothing_more()
    {
        var slot = _scenario.OpenSlot();
        await HandleAsync(slot);

        (await HandleAsync(slot)).Should().Be(new PickupScheduled(Shipment));

        _scenario.DeliveryJobs.All.Should().ContainSingle();
        _scenario.PickupSlots.ReservedIn(slot.Id).Should().Be(1);
    }

    private Task<IPickupDecision> HandleAsync(PickupSlot slot) =>
        _scenario
            .SchedulePickupHandler()
            .HandleAsync(
                new SchedulePickup(Shipment, Tracking, slot.Id, Destination),
                CancellationToken.None
            );
}
