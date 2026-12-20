using Waybill.Delivery.Domain.Events;
using Waybill.SharedKernel;
using PickupSlotId = Waybill.Delivery.Contracts.PickupSlotId;

namespace Waybill.Delivery.Domain;

/// <summary>
/// The physical handling of one shipment: pickup in a reserved slot, then up to
/// <see cref="MaxAttempts"/> delivery attempts, to the door or to a locker, as it was booked. From a
/// locker the recipient collects the parcels with a code.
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

    /// <summary>The locker to deliver to; none for a delivery to the door.</summary>
    public LockerId? LockerId { get; private init; }

    public DeliveryStatus Status { get; private set; } = DeliveryStatus.AwaitingPickup;

    /// <summary>The courier who actually collected the parcels; set at pickup.</summary>
    public CourierId? PickedUpBy { get; private set; }

    public DateTimeOffset? PickedUpAt { get; private set; }

    public DateTimeOffset? DeliveredAt { get; private set; }

    /// <summary>The code that opens the locker; set when the parcels are placed in it.</summary>
    public PickupCode? PickupCode { get; private set; }

    public IReadOnlyList<DeliveryAttempt> Attempts => _attempts;

    public static DeliveryJob Schedule(
        ShipmentId shipmentId,
        TrackingNumber trackingNumber,
        PickupSlot pickupSlot,
        CourierId assignedCourier,
        DateTimeOffset now,
        LockerId? lockerId = null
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
            LockerId = lockerId,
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

        if (LockerId is not null)
        {
            return new RuleViolation("A shipment to a locker cannot be handed over at the door.");
        }

        _attempts.Add(DeliveryAttempt.Delivered(receivedBy, now));
        Status = DeliveryStatus.Delivered;
        DeliveredAt = now;
        var delivered = new ParcelDelivered(ShipmentId, TrackingNumber, receivedBy, now);
        Raise(delivered);
        return delivered;
    }

    /// <summary>Records a successful attempt: the parcels wait in the locker they were booked to.</summary>
    public Result<ParcelPlacedInLocker> PlaceInLocker(PickupCode pickupCode, DateTimeOffset now)
    {
        if (Status != DeliveryStatus.PickedUp)
        {
            return Refusal("placed in a locker");
        }

        if (LockerId is null)
        {
            return new RuleViolation("A shipment to the door cannot be placed in a locker.");
        }

        _attempts.Add(DeliveryAttempt.Delivered(LockerId.Value, now));
        Status = DeliveryStatus.InLocker;
        PickupCode = pickupCode;
        var placed = new ParcelPlacedInLocker(
            ShipmentId,
            TrackingNumber,
            LockerId,
            pickupCode,
            now
        );
        Raise(placed);
        return placed;
    }

    /// <summary>The recipient takes the parcels out of the locker, which needs the right code.</summary>
    public Result<ParcelCollected> Collect(PickupCode pickupCode, DateTimeOffset now)
    {
        if (Status != DeliveryStatus.InLocker || LockerId is null)
        {
            return Refusal("collected from a locker");
        }

        if (pickupCode != PickupCode)
        {
            return new RuleViolation("The pickup code is wrong.");
        }

        Status = DeliveryStatus.Delivered;
        DeliveredAt = now;
        var collected = new ParcelCollected(ShipmentId, TrackingNumber, LockerId, now);
        Raise(collected);
        return collected;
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
