using Waybill.SharedKernel;

namespace Waybill.Shipments.Domain.Events;

public sealed record ShipmentConfirmed(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    Party Sender,
    Party Recipient,
    DateTimeOffset OccurredAt
) : IDomainEvent;
