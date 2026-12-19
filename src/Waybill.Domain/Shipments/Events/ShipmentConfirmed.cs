using Waybill.Domain.Common;

namespace Waybill.Domain.Shipments.Events;

public sealed record ShipmentConfirmed(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    Party Sender,
    Party Recipient,
    DateTimeOffset OccurredAt
) : IDomainEvent;
