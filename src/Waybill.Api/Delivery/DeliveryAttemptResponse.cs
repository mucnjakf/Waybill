using Waybill.Domain.Delivery;

namespace Waybill.Api.Delivery;

public sealed record DeliveryAttemptResponse(
    DateTimeOffset AttemptedAt,
    bool Successful,
    string? ReceivedBy,
    string? FailureReason
)
{
    public static DeliveryAttemptResponse From(DeliveryAttempt attempt) =>
        new(attempt.AttemptedAt, attempt.Successful, attempt.ReceivedBy, attempt.FailureReason);
}
