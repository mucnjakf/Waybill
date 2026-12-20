using Waybill.SharedKernel;
using Waybill.Shipments.Domain.Events;

namespace Waybill.Shipments.Domain;

/// <summary>
/// A customer's request to move parcels from a sender to a recipient. Owns the booking lifecycle:
/// a shipment is created as pending, then confirmed or rejected, and may be redirected or cancelled
/// until pickup.
/// </summary>
public sealed class Shipment : AggregateRoot
{
    private readonly List<Parcel> _parcels = [];

    private Shipment() { }

    public required ShipmentId Id { get; init; }

    public required TrackingNumber TrackingNumber { get; init; }

    public required Party Sender { get; init; }

    /// <summary>Set by <see cref="Create"/>; its address changes when the shipment is redirected.</summary>
    public Party Recipient { get; private set; } = null!;

    public IReadOnlyList<Parcel> Parcels => _parcels;

    public required ServiceLevel ServiceLevel { get; init; }

    public required Money Price { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public ShipmentStatus Status { get; private set; } = ShipmentStatus.Pending;

    public string? RejectionReason { get; private set; }

    public DateTimeOffset? ConfirmedAt { get; private set; }

    public DateTimeOffset? RejectedAt { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    public DateTimeOffset? PickedUpAt { get; private set; }

    public DateTimeOffset? DeliveredAt { get; private set; }

    public static Shipment Create(
        TrackingNumber trackingNumber,
        Party sender,
        Party recipient,
        IReadOnlyCollection<Parcel> parcels,
        ServiceLevel serviceLevel,
        Money price,
        DateTimeOffset now
    )
    {
        if (parcels.Count == 0)
        {
            throw new DomainException("A shipment must contain at least one parcel.");
        }

        var shipment = new Shipment
        {
            Id = ShipmentId.New(now),
            TrackingNumber = trackingNumber,
            Sender = sender,
            Recipient = recipient,
            ServiceLevel = serviceLevel,
            Price = price,
            CreatedAt = now,
        };
        shipment._parcels.AddRange(parcels);
        return shipment;
    }

    public void Confirm(DateTimeOffset now)
    {
        EnsurePending("confirmed");
        Status = ShipmentStatus.Confirmed;
        ConfirmedAt = now;
        Raise(new ShipmentConfirmed(Id, TrackingNumber, Sender, Recipient, now));
    }

    public void Reject(string reason, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        EnsurePending("rejected");
        Status = ShipmentStatus.Rejected;
        RejectionReason = reason;
        RejectedAt = now;
        Raise(new ShipmentRejected(Id, TrackingNumber, reason, now));
    }

    /// <summary>
    /// Changes the delivery address; only a confirmed shipment that has not been picked up can be
    /// redirected. The price stays as agreed at the booking.
    /// </summary>
    public Result<ShipmentRedirected> Redirect(Address address, DateTimeOffset now)
    {
        if (Status != ShipmentStatus.Confirmed)
        {
            return new RuleViolation(
                $"A shipment in status {Status} cannot be redirected; only confirmed shipments awaiting pickup can."
            );
        }

        Recipient = Recipient with { Address = address };
        var redirected = new ShipmentRedirected(Id, TrackingNumber, now);
        Raise(redirected);
        return redirected;
    }

    /// <summary>Cancels the shipment; only a confirmed shipment that has not been picked up can be cancelled.</summary>
    public Result<ShipmentCancelled> Cancel(DateTimeOffset now)
    {
        if (Status != ShipmentStatus.Confirmed)
        {
            return new RuleViolation(
                $"A shipment in status {Status} cannot be cancelled; only confirmed shipments awaiting pickup can."
            );
        }

        Status = ShipmentStatus.Cancelled;
        CancelledAt = now;
        var cancelled = new ShipmentCancelled(Id, TrackingNumber, now);
        Raise(cancelled);
        return cancelled;
    }

    /// <summary>Records that the parcels were picked up. Has no effect unless the shipment is confirmed.</summary>
    public void MarkPickedUp(DateTimeOffset at)
    {
        if (Status == ShipmentStatus.Confirmed)
        {
            Status = ShipmentStatus.PickedUp;
            PickedUpAt = at;
        }
    }

    /// <summary>Records that the parcels were delivered. Has no effect unless the shipment is under way.</summary>
    public void MarkDelivered(DateTimeOffset at)
    {
        if (Status is ShipmentStatus.Confirmed or ShipmentStatus.PickedUp)
        {
            Status = ShipmentStatus.Delivered;
            DeliveredAt = at;
        }
    }

    private void EnsurePending(string action)
    {
        if (Status != ShipmentStatus.Pending)
        {
            throw new DomainException($"A shipment in status {Status} cannot be {action}.");
        }
    }
}
