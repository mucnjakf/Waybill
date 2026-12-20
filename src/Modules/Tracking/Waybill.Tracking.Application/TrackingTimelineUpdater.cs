using Waybill.BuildingBlocks.Application;
using Waybill.Delivery.Contracts;
using Waybill.SharedKernel;
using Waybill.Shipments.Contracts;
using Waybill.Tracking.Domain;

namespace Waybill.Tracking.Application;

/// <summary>Builds the public tracking timeline from the integration events of the other contexts.</summary>
public sealed class TrackingTimelineUpdater(ITrackingEventRepository trackingEvents)
    : IIntegrationEventHandler<ShipmentConfirmed>,
        IIntegrationEventHandler<ShipmentCancelled>,
        IIntegrationEventHandler<ParcelPickedUp>,
        IIntegrationEventHandler<DeliveryAttemptFailed>,
        IIntegrationEventHandler<ParcelDelivered>,
        IIntegrationEventHandler<ParcelPlacedInLocker>,
        IIntegrationEventHandler<ParcelCollected>
{
    public Task HandleAsync(
        ShipmentConfirmed integrationEvent,
        CancellationToken cancellationToken
    ) =>
        RecordAsync(
            integrationEvent.TrackingNumber,
            integrationEvent.ShipmentId,
            TrackingEventType.Booked,
            TrackingDescriptions.Booked,
            integrationEvent.OccurredAt,
            cancellationToken
        );

    public Task HandleAsync(
        ShipmentCancelled integrationEvent,
        CancellationToken cancellationToken
    ) =>
        RecordAsync(
            integrationEvent.TrackingNumber,
            integrationEvent.ShipmentId,
            TrackingEventType.Cancelled,
            TrackingDescriptions.Cancelled,
            integrationEvent.OccurredAt,
            cancellationToken
        );

    public Task HandleAsync(ParcelPickedUp integrationEvent, CancellationToken cancellationToken) =>
        RecordAsync(
            integrationEvent.TrackingNumber,
            integrationEvent.ShipmentId,
            TrackingEventType.PickedUp,
            TrackingDescriptions.PickedUp(integrationEvent.Courier),
            integrationEvent.OccurredAt,
            cancellationToken
        );

    public Task HandleAsync(
        DeliveryAttemptFailed integrationEvent,
        CancellationToken cancellationToken
    ) =>
        RecordAsync(
            integrationEvent.TrackingNumber,
            integrationEvent.ShipmentId,
            TrackingEventType.DeliveryAttemptFailed,
            TrackingDescriptions.DeliveryAttemptFailed(
                integrationEvent.AttemptNumber,
                integrationEvent.Reason
            ),
            integrationEvent.OccurredAt,
            cancellationToken
        );

    public Task HandleAsync(
        ParcelDelivered integrationEvent,
        CancellationToken cancellationToken
    ) =>
        RecordAsync(
            integrationEvent.TrackingNumber,
            integrationEvent.ShipmentId,
            TrackingEventType.Delivered,
            TrackingDescriptions.Delivered(integrationEvent.ReceivedBy),
            integrationEvent.OccurredAt,
            cancellationToken
        );

    public Task HandleAsync(
        ParcelPlacedInLocker integrationEvent,
        CancellationToken cancellationToken
    ) =>
        RecordAsync(
            integrationEvent.TrackingNumber,
            integrationEvent.ShipmentId,
            TrackingEventType.PlacedInLocker,
            TrackingDescriptions.PlacedInLocker(integrationEvent.LockerId.Value),
            integrationEvent.OccurredAt,
            cancellationToken
        );

    public Task HandleAsync(
        ParcelCollected integrationEvent,
        CancellationToken cancellationToken
    ) =>
        RecordAsync(
            integrationEvent.TrackingNumber,
            integrationEvent.ShipmentId,
            TrackingEventType.CollectedFromLocker,
            TrackingDescriptions.CollectedFromLocker(integrationEvent.LockerId.Value),
            integrationEvent.OccurredAt,
            cancellationToken
        );

    private Task RecordAsync(
        TrackingNumber trackingNumber,
        ShipmentId shipmentId,
        TrackingEventType type,
        string description,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken
    ) =>
        trackingEvents.AddAsync(
            TrackingEvent.Record(trackingNumber, shipmentId, type, description, occurredAt),
            cancellationToken
        );
}
