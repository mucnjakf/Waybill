using Waybill.SharedKernel;

namespace Waybill.Delivery.Contracts;

/// <summary>Identifies a pickup slot.</summary>
public sealed record PickupSlotId : ISingleValueObject<PickupSlotId, Guid>
{
    private PickupSlotId(Guid value) => Value = value;

    public Guid Value { get; }

    public static PickupSlotId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));

    public static PickupSlotId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
