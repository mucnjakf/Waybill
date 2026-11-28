using Waybill.Domain.Common;

namespace Waybill.Domain.Delivery.Events;

public sealed record DeliveryAttemptFailed(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    int AttemptNumber,
    string Reason,
    DateTimeOffset OccurredAt
) : IDomainEvent;
