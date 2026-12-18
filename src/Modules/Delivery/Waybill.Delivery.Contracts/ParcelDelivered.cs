using Waybill.SharedKernel;

namespace Waybill.Delivery.Contracts;

/// <summary>The parcels of a shipment were delivered.</summary>
public sealed record ParcelDelivered(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    string ReceivedBy,
    DateTimeOffset OccurredAt
) : IIntegrationEvent;
