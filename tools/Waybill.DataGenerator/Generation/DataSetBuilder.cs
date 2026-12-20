using System.Globalization;
using Waybill.Billing.Domain;
using Waybill.DataGenerator.Rows;
using Waybill.Delivery.Domain;
using Waybill.Notifications.Domain;
using Waybill.Shipments.Domain;
using Waybill.Tracking.Domain;

namespace Waybill.DataGenerator.Generation;

/// <summary>
/// Writes the rows that the monolith would have written for a booking and its lifecycle: the same
/// statuses, the same tracking texts, the same notifications to the same people, and the steps of a
/// request a few milliseconds apart in the order the monolith takes them.
/// </summary>
public sealed class DataSetBuilder(DataSetRandom random)
{
    /// <summary>
    /// Seeded provider message identifiers start here, so that they never repeat those the mock
    /// provider issues while the system runs, which start at 1.
    /// </summary>
    private const long FirstMessageNumber = 900_000_000_001;

    private readonly List<ShipmentRow> _shipments = [];

    private readonly List<PaymentRow> _payments = [];

    private readonly List<DeliveryJobRow> _deliveryJobs = [];

    private readonly List<TrackingEventRow> _trackingEvents = [];

    private readonly List<NotificationRow> _notifications = [];

    private long _nextMessageNumber = FirstMessageNumber;

    public void Add(Booking booking, Lifecycle lifecycle)
    {
        var shipmentId = random.Version7(lifecycle.BookedAt);
        var authorizedAt = lifecycle.BookedAt + random.Milliseconds(20, 80);
        var scheduledAt = authorizedAt + random.Milliseconds(5, 30);
        var confirmedAt = scheduledAt + random.Milliseconds(5, 30);
        var steps = new Steps(this, random, booking, shipmentId);

        steps.Track(TrackingEventType.Booked, TrackingDescriptions.Booked, confirmedAt);
        steps.Notify(
            NotificationTemplate.BookingConfirmed,
            confirmedAt + random.Milliseconds(40, 200)
        );

        DateTimeOffset? voidedAt = null;
        if (lifecycle.CancelledAt is { } cancelledAt)
        {
            steps.Track(TrackingEventType.Cancelled, TrackingDescriptions.Cancelled, cancelledAt);
            voidedAt = cancelledAt + random.Milliseconds(20, 120);
            steps.Notify(
                NotificationTemplate.BookingCancelled,
                voidedAt.Value + random.Milliseconds(20, 150)
            );
        }

        DateTimeOffset? capturedAt = null;
        if (lifecycle.PickedUpAt is { } pickedUpAt)
        {
            steps.Track(
                TrackingEventType.PickedUp,
                TrackingDescriptions.PickedUp(booking.Courier.Value),
                pickedUpAt
            );
            capturedAt = pickedUpAt + random.Milliseconds(20, 120);
            steps.Notify(
                NotificationTemplate.ParcelPickedUp,
                capturedAt.Value + random.Milliseconds(20, 150)
            );
        }

        var attempts = lifecycle
            .Attempts.Select((attempt, index) => Attempt(steps, attempt, index + 1))
            .ToList();
        var deliveredAt = attempts.LastOrDefault(a => a.Successful)?.AttemptedAt;

        _shipments.Add(
            new ShipmentRow(
                shipmentId,
                booking.TrackingNumber,
                booking.ServiceLevel,
                ShipmentStatusOf(lifecycle.Stage),
                lifecycle.BookedAt,
                confirmedAt,
                lifecycle.CancelledAt,
                lifecycle.PickedUpAt,
                deliveredAt,
                booking.Price,
                booking.Sender,
                booking.Recipient,
                booking.Parcels
            )
        );
        _payments.Add(
            new PaymentRow(
                random.Version7(authorizedAt),
                shipmentId,
                authorizedAt,
                PaymentStatusOf(lifecycle.Stage),
                $"AUTH-{shipmentId:N}",
                capturedAt,
                voidedAt,
                booking.Price
            )
        );
        _deliveryJobs.Add(
            new DeliveryJobRow(
                random.Version7(scheduledAt),
                shipmentId,
                booking.TrackingNumber,
                booking.Slot.Area,
                booking.Slot.Id,
                booking.Courier.Value,
                scheduledAt,
                DeliveryStatusOf(lifecycle.Stage),
                lifecycle.PickedUpAt is null ? null : booking.Courier.Value,
                lifecycle.PickedUpAt,
                deliveredAt,
                attempts
            )
        );
    }

    public DataSet Build(IReadOnlyList<PickupSlotRow> pickupSlots) =>
        new(pickupSlots, _shipments, _payments, _deliveryJobs, _trackingEvents, _notifications);

    private AttemptRow Attempt(Steps steps, PlannedAttempt attempt, int number)
    {
        if (attempt.FailureReason is { } reason)
        {
            steps.Track(
                TrackingEventType.DeliveryAttemptFailed,
                TrackingDescriptions.DeliveryAttemptFailed(number, reason),
                attempt.At
            );
            steps.Notify(
                NotificationTemplate.DeliveryAttemptFailed,
                attempt.At + random.Milliseconds(20, 150)
            );
            return new AttemptRow(attempt.At, Successful: false, ReceivedBy: null, reason);
        }

        var receivedBy = attempt.ReceivedBy
            ?? throw new InvalidOperationException("A delivered attempt names its receiver.");
        steps.Track(
            TrackingEventType.Delivered,
            TrackingDescriptions.Delivered(receivedBy),
            attempt.At
        );
        steps.Notify(
            NotificationTemplate.ParcelDelivered,
            attempt.At + random.Milliseconds(20, 150)
        );
        return new AttemptRow(attempt.At, Successful: true, receivedBy, FailureReason: null);
    }

    private static ShipmentStatus ShipmentStatusOf(Stage stage) =>
        stage switch
        {
            Stage.AwaitingPickup => ShipmentStatus.Confirmed,
            Stage.InTransit => ShipmentStatus.PickedUp,
            Stage.Delivered => ShipmentStatus.Delivered,
            Stage.Cancelled => ShipmentStatus.Cancelled,
        };

    private static PaymentStatus PaymentStatusOf(Stage stage) =>
        stage switch
        {
            Stage.AwaitingPickup => PaymentStatus.Authorized,
            Stage.InTransit or Stage.Delivered => PaymentStatus.Captured,
            Stage.Cancelled => PaymentStatus.Voided,
        };

    private static DeliveryStatus DeliveryStatusOf(Stage stage) =>
        stage switch
        {
            Stage.AwaitingPickup => DeliveryStatus.AwaitingPickup,
            Stage.InTransit => DeliveryStatus.PickedUp,
            Stage.Delivered => DeliveryStatus.Delivered,
            Stage.Cancelled => DeliveryStatus.Cancelled,
        };

    /// <summary>Records the tracking events and notifications of one shipment.</summary>
    private sealed class Steps(
        DataSetBuilder builder,
        DataSetRandom random,
        Booking booking,
        Guid shipmentId
    )
    {
        public void Track(TrackingEventType type, string description, DateTimeOffset at) =>
            builder._trackingEvents.Add(
                new TrackingEventRow(
                    random.Version7(at),
                    booking.TrackingNumber,
                    shipmentId,
                    type,
                    description,
                    at
                )
            );

        /// <summary>The same channel and recipient as the application's notification sender.</summary>
        public void Notify(NotificationTemplate template, DateTimeOffset at)
        {
            var (channel, recipient) = template switch
            {
                NotificationTemplate.BookingConfirmed
                or NotificationTemplate.BookingCancelled
                or NotificationTemplate.ParcelDelivered => (
                    NotificationChannel.Email,
                    booking.Sender.Email
                ),
                NotificationTemplate.ParcelPickedUp => (
                    NotificationChannel.Email,
                    booking.Recipient.Email
                ),
                NotificationTemplate.DeliveryAttemptFailed or NotificationTemplate.ParcelInLocker =>
                    (NotificationChannel.Sms, booking.Recipient.Phone),
            };
            builder._notifications.Add(
                new NotificationRow(
                    random.Version7(at),
                    shipmentId,
                    channel,
                    recipient,
                    template,
                    NotificationStatus.Sent,
                    at,
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"MSG-{builder._nextMessageNumber++:D12}"
                    )
                )
            );
        }
    }
}
