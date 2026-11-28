using Waybill.Domain.Common;

namespace Waybill.Domain.Billing.Events;

public sealed record PaymentCaptured(
    PaymentId PaymentId,
    ShipmentId ShipmentId,
    Money Amount,
    DateTimeOffset OccurredAt
) : IDomainEvent;
