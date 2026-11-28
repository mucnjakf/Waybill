using Waybill.Domain.Common;

namespace Waybill.Domain.Tracking;

/// <summary>One entry in the public tracking timeline of a shipment. Immutable once recorded.</summary>
public sealed class TrackingEvent
{
    private TrackingEvent() { }

    public required TrackingEventId Id { get; init; }

    public required TrackingNumber TrackingNumber { get; init; }

    public required ShipmentId ShipmentId { get; init; }

    public required TrackingEventType Type { get; init; }

    public required string Description { get; init; }

    public required DateTimeOffset OccurredAt { get; init; }

    public static TrackingEvent Record(
        TrackingNumber trackingNumber,
        ShipmentId shipmentId,
        TrackingEventType type,
        string description,
        DateTimeOffset occurredAt
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        return new TrackingEvent
        {
            Id = TrackingEventId.New(occurredAt),
            TrackingNumber = trackingNumber,
            ShipmentId = shipmentId,
            Type = type,
            Description = description,
            OccurredAt = occurredAt,
        };
    }
}
