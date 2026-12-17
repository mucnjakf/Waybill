using System.Globalization;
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
        IDomainEventHandler<ParcelDelivered>
{
    public Task HandleAsync(ShipmentConfirmed domainEvent, CancellationToken cancellationToken) =>
        RecordAsync(
            domainEvent.TrackingNumber,
            domainEvent.ShipmentId,
            TrackingEventType.Booked,
            "The shipment was booked.",
            domainEvent.OccurredAt,
            cancellationToken
        );

    public Task HandleAsync(ShipmentCancelled domainEvent, CancellationToken cancellationToken) =>
        RecordAsync(
            domainEvent.TrackingNumber,
            domainEvent.ShipmentId,
            TrackingEventType.Cancelled,
            "The shipment was cancelled.",
            domainEvent.OccurredAt,
            cancellationToken
        );

    public Task HandleAsync(ParcelPickedUp domainEvent, CancellationToken cancellationToken) =>
        RecordAsync(
            domainEvent.TrackingNumber,
            domainEvent.ShipmentId,
            TrackingEventType.PickedUp,
            $"The parcels were picked up by courier {domainEvent.Courier}.",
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
            string.Create(
                CultureInfo.InvariantCulture,
                $"Delivery attempt {domainEvent.AttemptNumber} failed: {domainEvent.Reason}"
            ),
            domainEvent.OccurredAt,
            cancellationToken
        );

    public Task HandleAsync(ParcelDelivered domainEvent, CancellationToken cancellationToken) =>
        RecordAsync(
            domainEvent.TrackingNumber,
            domainEvent.ShipmentId,
            TrackingEventType.Delivered,
            $"The parcels were delivered and received by {domainEvent.ReceivedBy}.",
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
