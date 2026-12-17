namespace Waybill.AcceptanceTests.Contract;

public sealed record Payment(
    Guid Id,
    Guid ShipmentId,
    PaymentStatus Status,
    Money Amount,
    string? DeclineReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CapturedAt,
    DateTimeOffset? VoidedAt
);
