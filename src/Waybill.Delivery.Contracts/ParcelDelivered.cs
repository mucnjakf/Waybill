using Waybill.Application.Common.Events;

namespace Waybill.Delivery.Contracts;

/// <summary>The parcels of a shipment were delivered.</summary>
public sealed record ParcelDelivered(
    Guid ShipmentId,
    string TrackingNumber,
    string ReceivedBy,
    DateTimeOffset OccurredAt
) : IIntegrationEvent;
