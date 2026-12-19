using Waybill.Application.Common.Events;

namespace Waybill.Delivery.Contracts;

/// <summary>An attempt to deliver the parcels of a shipment failed.</summary>
public sealed record DeliveryAttemptFailed(
    Guid ShipmentId,
    string TrackingNumber,
    int AttemptNumber,
    string Reason,
    DateTimeOffset OccurredAt
) : IIntegrationEvent;
