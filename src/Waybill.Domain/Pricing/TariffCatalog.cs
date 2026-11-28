using Waybill.Domain.Common;

namespace Waybill.Domain.Pricing;

/// <summary>
/// The reference tariff table: 3 service levels × 4 zones × 5 weight bands = 60 tariffs.
/// Price = band base price × service-level factor × zone factor.
/// </summary>
public static class TariffCatalog
{
    public const decimal MaxParcelWeightKg = 30m;

    public static IReadOnlyList<WeightBand> WeightBands { get; } =
    [
        new(0m, 1m, 3.50m),
        new(1m, 3m, 5.00m),
        new(3m, 5m, 6.50m),
        new(5m, 10m, 9.00m),
        new(10m, MaxParcelWeightKg, 14.00m),
    ];

    public static IReadOnlyList<Tariff> Default()
    {
        var serviceLevels = Enum.GetValues<ServiceLevel>();
        var zones = Enum.GetValues<TariffZone>();
        List<Tariff> tariffs =
        [
            with(capacity: serviceLevels.Length * zones.Length * WeightBands.Count),
        ];

        var nextId = 1;
        foreach (var serviceLevel in serviceLevels)
        {
            foreach (var zone in zones)
            {
                foreach (var band in WeightBands)
                {
                    var price = Money.Eur(
                        band.BasePrice * serviceLevel.PriceFactor * zone.PriceFactor
                    );
                    tariffs.Add(
                        Tariff.For(TariffId.From(nextId++), serviceLevel, zone, band, price)
                    );
                }
            }
        }

        return tariffs;
    }
}
