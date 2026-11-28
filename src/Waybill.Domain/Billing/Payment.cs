using Waybill.Domain.Billing.Events;
using Waybill.Domain.Common;

namespace Waybill.Domain.Billing;

/// <summary>
/// The payment for a shipment. It is authorised when the shipment is booked, captured when the
/// parcel is picked up, and voided if the booking is rejected or cancelled before pickup.
/// </summary>
public sealed class Payment : AggregateRoot
{
    private Payment() { }

    public required PaymentId Id { get; init; }

    public required ShipmentId ShipmentId { get; init; }

    public required Money Amount { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>Set by the factories; afterwards it changes only through <see cref="Capture"/> and <see cref="Void"/>.</summary>
    public PaymentStatus Status { get; private set; }

    /// <summary>The provider's authorisation reference; set only for authorised payments.</summary>
    public string? ProviderReference { get; private init; }

    /// <summary>Why the provider declined; set only for declined payments.</summary>
    public string? DeclineReason { get; private init; }

    public DateTimeOffset? CapturedAt { get; private set; }

    public DateTimeOffset? VoidedAt { get; private set; }

    public static Payment Authorized(
        ShipmentId shipmentId,
        Money amount,
        string providerReference,
        DateTimeOffset now
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(providerReference);
        return new Payment
        {
            Id = PaymentId.New(now),
            ShipmentId = shipmentId,
            Amount = amount,
            CreatedAt = now,
            Status = PaymentStatus.Authorized,
            ProviderReference = providerReference,
        };
    }

    public static Payment Declined(
        ShipmentId shipmentId,
        Money amount,
        string reason,
        DateTimeOffset now
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        return new Payment
        {
            Id = PaymentId.New(now),
            ShipmentId = shipmentId,
            Amount = amount,
            CreatedAt = now,
            Status = PaymentStatus.Declined,
            DeclineReason = reason,
        };
    }

    public Result<PaymentCaptured> Capture(DateTimeOffset now)
    {
        if (Status != PaymentStatus.Authorized)
        {
            return Refusal("captured");
        }

        Status = PaymentStatus.Captured;
        CapturedAt = now;
        var captured = new PaymentCaptured(Id, ShipmentId, Amount, now);
        Raise(captured);
        return captured;
    }

    public Result<PaymentVoided> Void(DateTimeOffset now)
    {
        if (Status != PaymentStatus.Authorized)
        {
            return Refusal("voided");
        }

        Status = PaymentStatus.Voided;
        VoidedAt = now;
        var voided = new PaymentVoided(Id, ShipmentId, now);
        Raise(voided);
        return voided;
    }

    private RuleViolation Refusal(string action) =>
        new($"A payment in status {Status} cannot be {action}.");
}
