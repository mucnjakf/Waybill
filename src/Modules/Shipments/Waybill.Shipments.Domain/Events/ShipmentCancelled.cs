using Waybill.SharedKernel;

namespace Waybill.Shipments.Domain.Events;

public sealed record ShipmentCancelled(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    DateTimeOffset OccurredAt
) : IDomainEvent;
