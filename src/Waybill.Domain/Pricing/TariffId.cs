using Waybill.Domain.Common;

namespace Waybill.Domain.Pricing;

/// <summary>Identifies a tariff in the reference tariff table.</summary>
public sealed record TariffId : ISingleValueObject<TariffId, int>
{
    private TariffId(int value) => Value = value;

    public int Value { get; }

    public static TariffId From(int value) =>
        value > 0
            ? new TariffId(value)
            : throw new DomainException("A tariff identifier is positive.");

    public override string ToString() =>
        Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
