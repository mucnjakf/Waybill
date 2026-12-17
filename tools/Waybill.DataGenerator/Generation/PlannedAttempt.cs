namespace Waybill.DataGenerator.Generation;

/// <summary>A delivery attempt: failed with a reason, or delivered to someone.</summary>
public sealed record PlannedAttempt(DateTimeOffset At, string? FailureReason, string? ReceivedBy)
{
    public static PlannedAttempt Failed(DateTimeOffset at, string reason) => new(at, reason, null);

    public static PlannedAttempt Delivered(DateTimeOffset at, string receivedBy) =>
        new(at, null, receivedBy);
}
