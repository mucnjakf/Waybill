namespace Waybill.Domain.Delivery;

/// <summary>
/// One attempt to hand a parcel over. Created only through <see cref="Delivered"/> or <see cref="Failed"/>,
/// so a successful attempt always has a receiver and a failed one always has a reason.
/// </summary>
public sealed record DeliveryAttempt
{
    private DeliveryAttempt() { }

    public DateTimeOffset AttemptedAt { get; private init; }

    public bool Successful { get; private init; }

    public string? ReceivedBy { get; private init; }

    public string? FailureReason { get; private init; }

    public static DeliveryAttempt Delivered(string receivedBy, DateTimeOffset at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(receivedBy);
        return new DeliveryAttempt
        {
            AttemptedAt = at,
            Successful = true,
            ReceivedBy = receivedBy,
        };
    }

    public static DeliveryAttempt Failed(string reason, DateTimeOffset at)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        return new DeliveryAttempt
        {
            AttemptedAt = at,
            Successful = false,
            FailureReason = reason,
        };
    }
}
