using Waybill.SharedKernel;

namespace Waybill.Delivery.Domain.Events;

public sealed record DeliveryAttemptFailed(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    int AttemptNumber,
    string Reason,
    DateTimeOffset OccurredAt
) : IDomainEvent;
