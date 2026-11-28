using Waybill.Domain.Common;

namespace Waybill.Domain.Billing.Events;

public sealed record PaymentVoided(
    PaymentId PaymentId,
    ShipmentId ShipmentId,
    DateTimeOffset OccurredAt
) : IDomainEvent;
