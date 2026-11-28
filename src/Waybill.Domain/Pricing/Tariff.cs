using Waybill.Domain.Common;

namespace Waybill.Domain.Pricing;

/// <summary>The price of one parcel for a service level, a zone and a weight band.</summary>
public sealed class Tariff
{
    private Tariff() { }

    public required TariffId Id { get; init; }

    public required ServiceLevel ServiceLevel { get; init; }

    public required TariffZone Zone { get; init; }

    /// <summary>Exclusive lower bound of the weight band.</summary>
    public required decimal MinWeightKg { get; init; }

    /// <summary>Inclusive upper bound of the weight band.</summary>
    public required decimal MaxWeightKg { get; init; }

    public required Money Price { get; init; }

    public static Tariff For(
        TariffId id,
        ServiceLevel serviceLevel,
        TariffZone zone,
        WeightBand weightBand,
        Money price
    ) =>
        new()
        {
            Id = id,
            ServiceLevel = serviceLevel,
            Zone = zone,
            MinWeightKg = weightBand.MinKg,
            MaxWeightKg = weightBand.MaxKg,
            Price = price,
        };

    public bool Covers(ServiceLevel serviceLevel, TariffZone zone, decimal weightKg) =>
        ServiceLevel == serviceLevel
        && Zone == zone
        && weightKg > MinWeightKg
        && weightKg <= MaxWeightKg;
}
