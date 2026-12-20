using Waybill.Application.Common;
using Waybill.Application.Common.Events;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery.Events;
using Waybill.Domain.Shipments.Events;
using Waybill.Domain.Tracking;

namespace Waybill.Application.Tracking;

/// <summary>Builds the public tracking timeline from the events of the other contexts.</summary>
public sealed class TrackingTimelineUpdater(
    ITrackingEventRepository trackingEvents,
    IUnitOfWork unitOfWork
)
    : IDomainEventHandler<ShipmentConfirmed>,
        IDomainEventHandler<ShipmentCancelled>,
        IDomainEventHandler<ParcelPickedUp>,
        IDomainEventHandler<DeliveryAttemptFailed>,
        IDomainEventHandler<ParcelDelivered>,
        IDomainEventHandler<ParcelPlacedInLocker>,
        IDomainEventHandler<ParcelCollected>
{
    public Task HandleAsync(ShipmentConfirmed domainEvent, CancellationToken cancellationToken) =>
        RecordAsync(
            domainEvent.TrackingNumber,
            domainEvent.ShipmentId,
            TrackingEventType.Booked,
            TrackingDescriptions.Booked,
            domainEvent.OccurredAt,
            cancellationToken
        );

    public Task HandleAsync(ShipmentCancelled domainEvent, CancellationToken cancellationToken) =>
        RecordAsync(
            domainEvent.TrackingNumber,
            domainEvent.ShipmentId,
            TrackingEventType.Cancelled,
            TrackingDescriptions.Cancelled,
            domainEvent.OccurredAt,
            cancellationToken
        );

    public Task HandleAsync(ParcelPickedUp domainEvent, CancellationToken cancellationToken) =>
        RecordAsync(
            domainEvent.TrackingNumber,
            domainEvent.ShipmentId,
            TrackingEventType.PickedUp,
            TrackingDescriptions.PickedUp(domainEvent.Courier),
            domainEvent.OccurredAt,
            cancellationToken
        );

    public Task HandleAsync(
        DeliveryAttemptFailed domainEvent,
        CancellationToken cancellationToken
    ) =>
        RecordAsync(
            domainEvent.TrackingNumber,
            domainEvent.ShipmentId,
            TrackingEventType.DeliveryAttemptFailed,
            TrackingDescriptions.DeliveryAttemptFailed(
                domainEvent.AttemptNumber,
                domainEvent.Reason
            ),
            domainEvent.OccurredAt,
            cancellationToken
        );

    public Task HandleAsync(ParcelDelivered domainEvent, CancellationToken cancellationToken) =>
        RecordAsync(
            domainEvent.TrackingNumber,
            domainEvent.ShipmentId,
            TrackingEventType.Delivered,
            TrackingDescriptions.Delivered(domainEvent.ReceivedBy),
            domainEvent.OccurredAt,
            cancellationToken
        );

    public Task HandleAsync(
        ParcelPlacedInLocker domainEvent,
        CancellationToken cancellationToken
    ) =>
        RecordAsync(
            domainEvent.TrackingNumber,
            domainEvent.ShipmentId,
            TrackingEventType.PlacedInLocker,
            TrackingDescriptions.PlacedInLocker(domainEvent.LockerId.Value),
            domainEvent.OccurredAt,
            cancellationToken
        );

    public Task HandleAsync(ParcelCollected domainEvent, CancellationToken cancellationToken) =>
        RecordAsync(
            domainEvent.TrackingNumber,
            domainEvent.ShipmentId,
            TrackingEventType.CollectedFromLocker,
            TrackingDescriptions.CollectedFromLocker(domainEvent.LockerId.Value),
            domainEvent.OccurredAt,
            cancellationToken
        );

    private async Task RecordAsync(
        TrackingNumber trackingNumber,
        ShipmentId shipmentId,
        TrackingEventType type,
        string description,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken
    )
    {
        trackingEvents.Add(
            TrackingEvent.Record(trackingNumber, shipmentId, type, description, occurredAt)
        );
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
