using System.Globalization;
using Waybill.Domain.Common;

namespace Waybill.Domain.Delivery;

/// <summary>One of the delivery areas, numbered 1 to <see cref="Count"/>, derived from the postal district.</summary>
public sealed record DeliveryArea : ISingleValueObject<DeliveryArea, int>
{
    public const int Count = 20;

    private DeliveryArea(int value) => Value = value;

    public int Value { get; }

    public static DeliveryArea For(PostalCode postalCode) => new(postalCode.District % Count + 1);

    public static DeliveryArea From(int value) =>
        value is >= 1 and <= Count
            ? new DeliveryArea(value)
            : throw new DomainException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"A delivery area is numbered 1 to {Count}."
                )
            );

    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
