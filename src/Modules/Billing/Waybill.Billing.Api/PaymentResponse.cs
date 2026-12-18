using Waybill.Billing.Domain;
using Waybill.BuildingBlocks.Api;

namespace Waybill.Billing.Api;

public sealed record PaymentResponse(
    Guid Id,
    Guid ShipmentId,
    PaymentStatus Status,
    MoneyDto Amount,
    string? DeclineReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CapturedAt,
    DateTimeOffset? VoidedAt
)
{
    public static PaymentResponse From(Payment payment) =>
        new(
            payment.Id.Value,
            payment.ShipmentId.Value,
            payment.Status,
            MoneyDto.From(payment.Amount),
            payment.DeclineReason,
            payment.CreatedAt,
            payment.CapturedAt,
            payment.VoidedAt
        );
}
