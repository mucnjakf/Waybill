using Waybill.SharedKernel;

namespace Waybill.Shipments.Domain.Events;

public sealed record ShipmentRejected(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    string Reason,
    DateTimeOffset OccurredAt
) : IDomainEvent;
