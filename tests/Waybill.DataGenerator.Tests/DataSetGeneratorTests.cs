using System.Text.Json;
using Waybill.DataGenerator.Rows;
using Waybill.DataGenerator.Tests.Support;
using Waybill.Domain.Billing;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery;
using Waybill.Domain.Notifications;
using Waybill.Domain.Shipments;
using Waybill.Domain.Tracking;

namespace Waybill.DataGenerator.Tests;

public sealed class DataSetGeneratorTests
{
    private static readonly DataSet DataSet = TestDataSets.Small;

    [Fact]
    public void The_same_seed_gives_the_same_data_set() =>
        JsonSerializer
            .Serialize(TestDataSets.Generate(shipments: 300))
            .Should()
            .Be(JsonSerializer.Serialize(TestDataSets.Generate(shipments: 300)));

    [Fact]
    public void Another_seed_gives_another_data_set() =>
        JsonSerializer
            .Serialize(TestDataSets.Generate(shipments: 300, seed: 1))
            .Should()
            .NotBe(JsonSerializer.Serialize(TestDataSets.Generate(shipments: 300)));

    [Fact]
    public void The_shipments_follow_the_preregistered_mix_exactly() =>
        DataSet
            .Shipments.GroupBy(s => s.Status)
            .ToDictionary(g => g.Key, g => g.Count())
            .Should()
            .BeEquivalentTo(
                new Dictionary<ShipmentStatus, int>
                {
                    [ShipmentStatus.Confirmed] = 200,
                    [ShipmentStatus.PickedUp] = 600,
                    [ShipmentStatus.Delivered] = 1100,
                    [ShipmentStatus.Cancelled] = 100,
                }
            );

    [Fact]
    public void Every_shipment_has_one_payment_and_one_delivery_job_in_the_matching_status()
    {
        var payments = DataSet.Payments.ToDictionary(p => p.ShipmentId);
        var jobs = DataSet.DeliveryJobs.ToDictionary(j => j.ShipmentId);

        payments.Should().HaveCount(DataSet.Shipments.Count);
        jobs.Should().HaveCount(DataSet.Shipments.Count);
        DataSet
            .Shipments.Select(s => (s.Status, payments[s.Id].Status, jobs[s.Id].Status))
            .Distinct()
            .Should()
            .BeEquivalentTo([
                (ShipmentStatus.Confirmed, PaymentStatus.Authorized, DeliveryStatus.AwaitingPickup),
                (ShipmentStatus.PickedUp, PaymentStatus.Captured, DeliveryStatus.PickedUp),
                (ShipmentStatus.Delivered, PaymentStatus.Captured, DeliveryStatus.Delivered),
                (ShipmentStatus.Cancelled, PaymentStatus.Voided, DeliveryStatus.Cancelled),
            ]);
        DataSet.Payments.Should().OnlyContain(p => p.Amount == ShipmentOf(p.ShipmentId).Price);
    }

    [Fact]
    public void Each_timeline_is_the_one_its_shipment_would_have_recorded()
    {
        var timelines = DataSet.TrackingEvents.ToLookup(e => e.ShipmentId);

        foreach (var shipment in DataSet.Shipments)
        {
            var events = timelines[shipment.Id].ToList();
            var types = events.Select(e => e.Type).ToList();
            var failures = types.Count(t => t == TrackingEventType.DeliveryAttemptFailed);
            types
                .Should()
                .Equal(
                    shipment.Status switch
                    {
                        ShipmentStatus.Confirmed => [TrackingEventType.Booked],
                        ShipmentStatus.Cancelled =>
                        [
                            TrackingEventType.Booked,
                            TrackingEventType.Cancelled,
                        ],
                        ShipmentStatus.PickedUp =>
                        [
                            TrackingEventType.Booked,
                            TrackingEventType.PickedUp,
                            .. Enumerable.Repeat(TrackingEventType.DeliveryAttemptFailed, failures),
                        ],
                        ShipmentStatus.Delivered =>
                        [
                            TrackingEventType.Booked,
                            TrackingEventType.PickedUp,
                            .. Enumerable.Repeat(TrackingEventType.DeliveryAttemptFailed, failures),
                            TrackingEventType.Delivered,
                        ],
                        ShipmentStatus.Pending or ShipmentStatus.Rejected => [],
                    },
                    "shipment {0} is {1}",
                    shipment.TrackingNumber,
                    shipment.Status
                );
            failures.Should().BeLessThan(DeliveryJob.MaxAttempts);
            events.Select(e => e.OccurredAt).Should().BeInAscendingOrder();
            events.Should().OnlyContain(e => e.OccurredAt < TestDataSets.HistoryEnd);
            events.Should().OnlyContain(e => e.TrackingNumber == shipment.TrackingNumber);
        }
    }

    [Fact]
    public void The_steps_of_a_shipment_are_recorded_in_the_order_the_system_takes_them()
    {
        var payments = DataSet.Payments.ToDictionary(p => p.ShipmentId);
        var jobs = DataSet.DeliveryJobs.ToDictionary(j => j.ShipmentId);

        foreach (var shipment in DataSet.Shipments)
        {
            var payment = payments[shipment.Id];
            var job = jobs[shipment.Id];
            shipment.CreatedAt.Should().BeBefore(payment.CreatedAt);
            payment.CreatedAt.Should().BeBefore(job.CreatedAt);
            job.CreatedAt.Should().BeBefore(shipment.ConfirmedAt);
            (shipment.PickedUpAt ?? shipment.ConfirmedAt)
                .Should()
                .BeOnOrAfter(shipment.ConfirmedAt);
            (shipment.DeliveredAt ?? TestDataSets.HistoryEnd)
                .Should()
                .BeOnOrBefore(TestDataSets.HistoryEnd);
            job.PickedUpAt.Should().Be(shipment.PickedUpAt);
            job.DeliveredAt.Should().Be(shipment.DeliveredAt);
            payment.CapturedAt.HasValue.Should().Be(shipment.PickedUpAt.HasValue);
            payment.VoidedAt.HasValue.Should().Be(shipment.CancelledAt.HasValue);
        }
    }

    [Fact]
    public void Notifications_go_to_the_people_and_on_the_channels_the_application_uses()
    {
        foreach (var notification in DataSet.Notifications)
        {
            var shipment = ShipmentOf(notification.ShipmentId);
            (notification.Channel, notification.Recipient)
                .Should()
                .Be(
                    notification.Template switch
                    {
                        NotificationTemplate.BookingConfirmed
                        or NotificationTemplate.BookingCancelled
                        or NotificationTemplate.ParcelDelivered => (
                            NotificationChannel.Email,
                            shipment.Sender.Email
                        ),
                        NotificationTemplate.ParcelPickedUp => (
                            NotificationChannel.Email,
                            shipment.Recipient.Email
                        ),
                        NotificationTemplate.DeliveryAttemptFailed
                        or NotificationTemplate.ParcelInLocker => (
                            NotificationChannel.Sms,
                            shipment.Recipient.Phone
                        ),
                    }
                );
        }

        DataSet.Notifications.Should().HaveSameCount(DataSet.TrackingEvents);
        DataSet.Notifications.Select(n => n.ProviderMessageId).Should().OnlyHaveUniqueItems();
    }

    [Fact]
    public void Each_slot_counts_the_bookings_that_hold_it_and_stays_within_capacity()
    {
        var active = DataSet
            .DeliveryJobs.Where(j => j.Status != DeliveryStatus.Cancelled)
            .GroupBy(j => j.PickupSlotId)
            .ToDictionary(g => g.Key, g => g.Count());

        DataSet
            .PickupSlots.Should()
            .HaveCount(70 * DeliveryArea.Count * PickupSlot.WindowStarts.Count);
        DataSet
            .PickupSlots.Should()
            .OnlyContain(s =>
                s.Reserved == active.GetValueOrDefault(s.Id) && s.Reserved <= s.Capacity
            );
    }

    [Fact]
    public void Shipments_awaiting_pickup_are_booked_into_the_bookable_window_and_the_rest_into_the_past()
    {
        var slots = DataSet.PickupSlots.ToDictionary(s => s.Id);
        var firstDate = TestDataSets.PickupSlots.FirstDate;

        foreach (var job in DataSet.DeliveryJobs)
        {
            var date = slots[job.PickupSlotId].Date;
            switch (job.Status)
            {
                case DeliveryStatus.AwaitingPickup:
                    date.Should().BeOnOrAfter(firstDate);
                    break;
                case DeliveryStatus.PickedUp or DeliveryStatus.Delivered:
                    date.Should().BeBefore(firstDate);
                    break;
            }

            ShipmentOf(job.ShipmentId).CreatedAt.Should().BeBefore(TestDataSets.HistoryEnd);
        }
    }

    [Fact]
    public void Every_value_is_one_the_domain_accepts()
    {
        foreach (var shipment in DataSet.Shipments)
        {
            (TrackingNumber.Create(shipment.TrackingNumber) is TrackingNumber).Should().BeTrue();
            (PostalCode.Create(shipment.Sender.Address.PostalCode) is PostalCode).Should().BeTrue();
            (PostalCode.Create(shipment.Recipient.Address.PostalCode) is PostalCode)
                .Should()
                .BeTrue();
            shipment.Sender.Email.Should().MatchRegex("^[a-z]+\\.[a-z]+\\.[0-9]+@example\\.com$");
            shipment.Parcels.Should().NotBeEmpty();
            foreach (var p in shipment.Parcels)
            {
                (Parcel.Create(p.WeightKg, p.LengthCm, p.WidthCm, p.HeightCm) is Parcel)
                    .Should()
                    .BeTrue();
            }
        }

        DataSet.Shipments.Select(s => s.TrackingNumber).Should().OnlyHaveUniqueItems();
        foreach (var job in DataSet.DeliveryJobs)
        {
            (CourierId.Create(job.AssignedCourier) is CourierId).Should().BeTrue();
            job.AssignedCourier.Should().StartWith($"C{job.Area:D2}-");
        }
    }

    [Fact]
    public void Identifiers_are_unique_version_7_uuids()
    {
        Guid[] ids =
        [
            .. DataSet.Shipments.Select(s => s.Id),
            .. DataSet.Payments.Select(p => p.Id),
            .. DataSet.DeliveryJobs.Select(j => j.Id),
            .. DataSet.TrackingEvents.Select(e => e.Id),
            .. DataSet.Notifications.Select(n => n.Id),
            .. DataSet.PickupSlots.Select(s => s.Id),
        ];

        ids.Should().OnlyHaveUniqueItems();
        ids.Should().OnlyContain(id => id.Version == 7 && id.Variant >= 8 && id.Variant <= 0xB);
    }

    private static ShipmentRow ShipmentOf(Guid id) => DataSet.Shipments.Single(s => s.Id == id);
}
