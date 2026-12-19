using Waybill.Application.Common.Events;

namespace Waybill.Shipments.Contracts;

/// <summary>A shipment was cancelled before pickup.</summary>
public sealed record ShipmentCancelled(
    Guid ShipmentId,
    string TrackingNumber,
    DateTimeOffset OccurredAt
) : IIntegrationEvent;
