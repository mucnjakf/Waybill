using Waybill.Domain.Delivery;
using Waybill.Domain.Delivery.Events;
using Waybill.Domain.Tests.Support;

namespace Waybill.Domain.Tests.Delivery;

public sealed class DeliveryJobTests
{
    [Fact]
    public void A_scheduled_job_awaits_pickup_by_its_assigned_courier()
    {
        var job = TestData.ScheduledDeliveryJob();

        job.Status.Should().Be(DeliveryStatus.AwaitingPickup);
        job.AssignedCourier.Value.Should().Be("C11-1");
        job.PickedUpBy.Should().BeNull();
    }

    [Fact]
    public void Confirming_pickup_records_the_courier_and_raises_parcel_picked_up()
    {
        var job = TestData.ScheduledDeliveryJob();
        var courier = CourierId.From("C11-2");

        var pickedUp = job.ConfirmPickup(courier, TestData.Now).ShouldSucceed();

        pickedUp
            .Should()
            .Be(new ParcelPickedUp(job.ShipmentId, job.TrackingNumber, courier, TestData.Now));
        job.Status.Should().Be(DeliveryStatus.PickedUp);
        job.PickedUpBy.Should().Be(courier);
    }

    [Fact]
    public void A_parcel_cannot_be_picked_up_twice() =>
        TestData
            .PickedUpDeliveryJob()
            .ConfirmPickup(CourierId.From("C11-1"), TestData.Now)
            .ShouldBeRefused();

    [Fact]
    public void A_parcel_cannot_be_delivered_before_pickup() =>
        TestData.ScheduledDeliveryJob().RecordDelivery("Ivo Ivić", TestData.Now).ShouldBeRefused();

    [Fact]
    public void Delivering_records_a_successful_attempt_and_raises_parcel_delivered()
    {
        var job = TestData.PickedUpDeliveryJob();

        job.RecordDelivery("Ivo Ivić", TestData.Now).ShouldSucceed();

        job.Status.Should().Be(DeliveryStatus.Delivered);
        job.Attempts.Should().ContainSingle().Which.ReceivedBy.Should().Be("Ivo Ivić");
        job.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<ParcelDelivered>();
    }

    [Fact]
    public void After_the_maximum_number_of_failed_attempts_the_delivery_fails()
    {
        var job = TestData.PickedUpDeliveryJob();

        for (var attempt = 1; attempt <= DeliveryJob.MaxAttempts; attempt++)
        {
            job.RecordFailedAttempt("Recipient not at home", TestData.Now)
                .ShouldSucceed()
                .AttemptNumber.Should()
                .Be(attempt);
        }

        job.Status.Should().Be(DeliveryStatus.Failed);
        job.RecordFailedAttempt("Recipient not at home", TestData.Now).ShouldBeRefused();
        job.RecordDelivery("Ivo Ivić", TestData.Now).ShouldBeRefused();
    }

    [Fact]
    public void A_job_awaiting_pickup_can_be_redirected_to_another_area()
    {
        var job = TestData.ScheduledDeliveryJob();
        var pickupArea = job.Area;

        job.Redirect(DeliveryArea.From(12)).ShouldSucceed().Should().Be(DeliveryArea.From(12));

        job.DeliveryArea.Should().Be(DeliveryArea.From(12));
        job.Area.Should().Be(pickupArea, "the parcels are still picked up at the sender");
    }

    [Fact]
    public void A_picked_up_job_cannot_be_redirected()
    {
        var job = TestData.PickedUpDeliveryJob();
        var deliveryArea = job.DeliveryArea;

        job.Redirect(DeliveryArea.From(12)).ShouldBeRefused();

        job.DeliveryArea.Should().Be(deliveryArea);
    }

    [Fact]
    public void A_job_awaiting_pickup_can_be_cancelled_and_names_the_slot_to_release()
    {
        var job = TestData.ScheduledDeliveryJob();

        var cancelled = job.Cancel(TestData.Now).ShouldSucceed();

        cancelled.PickupSlotId.Should().Be(job.PickupSlotId);
        job.Status.Should().Be(DeliveryStatus.Cancelled);
    }

    [Fact]
    public void A_picked_up_job_cannot_be_cancelled() =>
        TestData.PickedUpDeliveryJob().Cancel(TestData.Now).ShouldBeRefused();
}
