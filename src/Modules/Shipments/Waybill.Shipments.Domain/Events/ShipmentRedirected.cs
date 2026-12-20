using Waybill.SharedKernel;

namespace Waybill.Shipments.Domain.Events;

public sealed record ShipmentRedirected(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    DateTimeOffset OccurredAt
) : IDomainEvent;
