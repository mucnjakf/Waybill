using Waybill.SharedKernel;

namespace Waybill.Billing.Domain.Events;

public sealed record PaymentCaptured(
    PaymentId PaymentId,
    ShipmentId ShipmentId,
    Money Amount,
    DateTimeOffset OccurredAt
) : IDomainEvent;
