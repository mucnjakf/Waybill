using Waybill.SharedKernel;

namespace Waybill.Billing.Domain.Events;

public sealed record PaymentVoided(
    PaymentId PaymentId,
    ShipmentId ShipmentId,
    DateTimeOffset OccurredAt
) : IDomainEvent;
