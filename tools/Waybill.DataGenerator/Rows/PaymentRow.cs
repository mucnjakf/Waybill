using Waybill.Domain.Billing;
using Waybill.SharedKernel;

namespace Waybill.DataGenerator.Rows;

public sealed record PaymentRow(
    Guid Id,
    Guid ShipmentId,
    DateTimeOffset CreatedAt,
    PaymentStatus Status,
    string ProviderReference,
    DateTimeOffset? CapturedAt,
    DateTimeOffset? VoidedAt,
    Money Amount
);
