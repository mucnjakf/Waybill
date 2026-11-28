using Waybill.Domain.Common;

namespace Waybill.Domain.Delivery.Events;

public sealed record ParcelDelivered(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    string ReceivedBy,
    DateTimeOffset OccurredAt
) : IDomainEvent;
