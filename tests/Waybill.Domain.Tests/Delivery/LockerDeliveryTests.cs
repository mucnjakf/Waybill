using Waybill.Domain.Common;
using Waybill.Domain.Delivery;
using Waybill.Domain.Delivery.Events;
using Waybill.Domain.Tests.Support;

namespace Waybill.Domain.Tests.Delivery;

public sealed class LockerDeliveryTests
{
    private static readonly LockerId Locker = LockerId.From("L02-1");

    private static readonly PickupCode Code = PickupCode.From("123456");

    [Fact]
    public void Placing_the_parcels_in_the_locker_keeps_the_code_and_raises_the_event()
    {
        var job = TestData.PickedUpDeliveryJob(Locker);

        var placed = job.PlaceInLocker(Code, TestData.Now).ShouldSucceed();

        job.Status.Should().Be(DeliveryStatus.InLocker);
        job.PickupCode.Should().Be(Code);
        job.DeliveredAt.Should().BeNull();
        job.Attempts.Should().ContainSingle().Which.ReceivedBy.Should().Be(Locker.Value);
        placed
            .Should()
            .Be(
                new ParcelPlacedInLocker(
                    job.ShipmentId,
                    job.TrackingNumber,
                    Locker,
                    Code,
                    TestData.Now
                )
            );
        job.DomainEvents.Should().ContainSingle().Which.Should().Be(placed);
    }

    [Fact]
    public void The_right_code_delivers_the_parcels()
    {
        var job = JobInLocker();

        var collected = job.Collect(Code, TestData.Now).ShouldSucceed();

        job.Status.Should().Be(DeliveryStatus.Delivered);
        job.DeliveredAt.Should().Be(TestData.Now);
        collected
            .Should()
            .Be(new ParcelCollected(job.ShipmentId, job.TrackingNumber, Locker, TestData.Now));
    }

    [Fact]
    public void A_wrong_code_leaves_the_parcels_in_the_locker()
    {
        var job = JobInLocker();

        job.Collect(PickupCode.From("654321"), TestData.Now).ShouldBeRefused();

        job.Status.Should().Be(DeliveryStatus.InLocker);
    }

    [Fact]
    public void Parcels_that_are_not_in_a_locker_cannot_be_collected()
    {
        TestData.PickedUpDeliveryJob(Locker).Collect(Code, TestData.Now).ShouldBeRefused();

        var collected = JobInLocker();
        collected.Collect(Code, TestData.Now).ShouldSucceed();
        collected.Collect(Code, TestData.Now).ShouldBeRefused();
    }

    [Fact]
    public void Parcels_cannot_be_placed_in_a_locker_before_pickup() =>
        TestData.ScheduledDeliveryJob(Locker).PlaceInLocker(Code, TestData.Now).ShouldBeRefused();

    [Fact]
    public void Parcels_are_handed_over_only_in_the_way_that_was_booked()
    {
        TestData.PickedUpDeliveryJob().PlaceInLocker(Code, TestData.Now).ShouldBeRefused();
        TestData
            .PickedUpDeliveryJob(Locker)
            .RecordDelivery("Ivo Ivić", TestData.Now)
            .ShouldBeRefused();
    }

    [Fact]
    public void A_locker_that_is_full_is_a_failed_attempt()
    {
        var job = TestData.PickedUpDeliveryJob(Locker);

        job.RecordFailedAttempt("The locker is full", TestData.Now).ShouldSucceed();

        job.Status.Should().Be(DeliveryStatus.PickedUp);
    }

    private static DeliveryJob JobInLocker()
    {
        var job = TestData.PickedUpDeliveryJob(Locker);
        job.PlaceInLocker(Code, TestData.Now).ShouldSucceed();
        return job;
    }
}
