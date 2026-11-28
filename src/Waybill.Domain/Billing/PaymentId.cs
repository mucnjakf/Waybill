using Waybill.Domain.Common;

namespace Waybill.Domain.Billing;

/// <summary>Identifies a payment.</summary>
public sealed record PaymentId : ISingleValueObject<PaymentId, Guid>
{
    private PaymentId(Guid value) => Value = value;

    public Guid Value { get; }

    public static PaymentId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));

    public static PaymentId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
