using Waybill.Domain.Common;

namespace Waybill.Domain.Delivery;

/// <summary>Identifies a delivery job.</summary>
public sealed record DeliveryJobId : ISingleValueObject<DeliveryJobId, Guid>
{
    private DeliveryJobId(Guid value) => Value = value;

    public Guid Value { get; }

    public static DeliveryJobId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));

    public static DeliveryJobId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
