using Waybill.SharedKernel;

namespace Waybill.Domain.Shipments.Events;

public sealed record ShipmentRejected(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    string Reason,
    DateTimeOffset OccurredAt
) : IDomainEvent;
