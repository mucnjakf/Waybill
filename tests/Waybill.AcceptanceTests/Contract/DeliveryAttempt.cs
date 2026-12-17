namespace Waybill.AcceptanceTests.Contract;

public sealed record DeliveryAttempt(
    DateTimeOffset AttemptedAt,
    bool Successful,
    string? ReceivedBy,
    string? FailureReason
);
