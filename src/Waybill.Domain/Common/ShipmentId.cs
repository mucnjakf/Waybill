namespace Waybill.Domain.Common;

/// <summary>Identifies a shipment in every context that refers to it.</summary>
public sealed record ShipmentId : ISingleValueObject<ShipmentId, Guid>
{
    private ShipmentId(Guid value) => Value = value;

    public Guid Value { get; }

    public static ShipmentId New(DateTimeOffset now) => new(Guid.CreateVersion7(now));

    public static ShipmentId From(Guid value) => new(value);

    public override string ToString() => Value.ToString();
}
