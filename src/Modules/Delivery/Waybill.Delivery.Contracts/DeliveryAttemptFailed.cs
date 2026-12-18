using Waybill.SharedKernel;

namespace Waybill.Delivery.Contracts;

/// <summary>An attempt to deliver the parcels of a shipment failed.</summary>
public sealed record DeliveryAttemptFailed(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    int AttemptNumber,
    string Reason,
    DateTimeOffset OccurredAt
) : IIntegrationEvent;
