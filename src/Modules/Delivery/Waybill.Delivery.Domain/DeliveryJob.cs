using Waybill.Delivery.Domain.Events;
using Waybill.SharedKernel;
using PickupSlotId = Waybill.Delivery.Contracts.PickupSlotId;

namespace Waybill.Delivery.Domain;

/// <summary>
/// The physical handling of one shipment: pickup in a reserved slot, then up to
/// <see cref="MaxAttempts"/> delivery attempts.
/// </summary>
public sealed class DeliveryJob : AggregateRoot
{
    public const int MaxAttempts = 3;

    private readonly List<DeliveryAttempt> _attempts = [];

    private DeliveryJob() { }

    public required DeliveryJobId Id { get; init; }

    public required ShipmentId ShipmentId { get; init; }

    public required TrackingNumber TrackingNumber { get; init; }

    public required DeliveryArea Area { get; init; }

    public required PickupSlotId PickupSlotId { get; init; }

    /// <summary>The courier planned for the pickup when the job was scheduled.</summary>
    public required CourierId AssignedCourier { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public DeliveryStatus Status { get; private set; } = DeliveryStatus.AwaitingPickup;

    /// <summary>The courier who actually collected the parcels; set at pickup.</summary>
    public CourierId? PickedUpBy { get; private set; }

    public DateTimeOffset? PickedUpAt { get; private set; }

    public DateTimeOffset? DeliveredAt { get; private set; }

    public IReadOnlyList<DeliveryAttempt> Attempts => _attempts;

    public static DeliveryJob Schedule(
        ShipmentId shipmentId,
        TrackingNumber trackingNumber,
        PickupSlot pickupSlot,
        CourierId assignedCourier,
        DateTimeOffset now
    ) =>
        new()
        {
            Id = DeliveryJobId.New(now),
            ShipmentId = shipmentId,
            TrackingNumber = trackingNumber,
            Area = pickupSlot.Area,
            PickupSlotId = pickupSlot.Id,
            AssignedCourier = assignedCourier,
            CreatedAt = now,
        };

    public Result<ParcelPickedUp> ConfirmPickup(CourierId courier, DateTimeOffset now)
    {
        if (Status != DeliveryStatus.AwaitingPickup)
        {
            return Refusal("picked up");
        }

        Status = DeliveryStatus.PickedUp;
        PickedUpBy = courier;
        PickedUpAt = now;
        var pickedUp = new ParcelPickedUp(ShipmentId, TrackingNumber, courier, now);
        Raise(pickedUp);
        return pickedUp;
    }

    public Result<ParcelDelivered> RecordDelivery(string receivedBy, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(receivedBy);
        if (Status != DeliveryStatus.PickedUp)
        {
            return Refusal("delivered");
        }

        _attempts.Add(DeliveryAttempt.Delivered(receivedBy, now));
        Status = DeliveryStatus.Delivered;
        DeliveredAt = now;
        var delivered = new ParcelDelivered(ShipmentId, TrackingNumber, receivedBy, now);
        Raise(delivered);
        return delivered;
    }

    public Result<DeliveryAttemptFailed> RecordFailedAttempt(string reason, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        if (Status != DeliveryStatus.PickedUp)
        {
            return Refusal("attempted");
        }

        _attempts.Add(DeliveryAttempt.Failed(reason, now));
        if (_attempts.Count >= MaxAttempts)
        {
            Status = DeliveryStatus.Failed;
        }

        var failed = new DeliveryAttemptFailed(
            ShipmentId,
            TrackingNumber,
            _attempts.Count,
            reason,
            now
        );
        Raise(failed);
        return failed;
    }

    public Result<DeliveryCancelled> Cancel(DateTimeOffset now)
    {
        if (Status != DeliveryStatus.AwaitingPickup)
        {
            return Refusal("cancelled");
        }

        Status = DeliveryStatus.Cancelled;
        var cancelled = new DeliveryCancelled(ShipmentId, TrackingNumber, PickupSlotId, now);
        Raise(cancelled);
        return cancelled;
    }

    private RuleViolation Refusal(string action) =>
        new($"A delivery in status {Status} cannot be {action}.");
}
