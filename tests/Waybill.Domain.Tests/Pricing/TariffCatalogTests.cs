using Waybill.Domain.Common;
using Waybill.Domain.Pricing;

namespace Waybill.Domain.Tests.Pricing;

public sealed class TariffCatalogTests
{
    private static readonly IReadOnlyList<Tariff> Tariffs = TariffCatalog.Default();

    public static TheoryData<decimal> CoveredWeights =>
        [0.1m, 1m, 1.01m, 3m, 5m, 9.99m, 10m, 29.99m, 30m];

    [Fact]
    public void The_catalog_has_one_tariff_per_service_level_zone_and_weight_band()
    {
        Tariffs.Should().HaveCount(3 * 4 * 5);
        Tariffs.Select(t => t.Id).Should().OnlyHaveUniqueItems();
    }

    [Theory]
    [MemberData(nameof(CoveredWeights))]
    public void Every_weight_up_to_the_maximum_is_covered_exactly_once(decimal weightKg)
    {
        foreach (var serviceLevel in Enum.GetValues<ServiceLevel>())
        {
            foreach (var zone in Enum.GetValues<TariffZone>())
            {
                Tariffs.Count(t => t.Covers(serviceLevel, zone, weightKg)).Should().Be(1);
            }
        }
    }

    [Fact]
    public void A_parcel_over_the_maximum_weight_is_not_covered() =>
        Tariffs.Should().NotContain(t => t.Covers(ServiceLevel.Standard, TariffZone.Local, 30.01m));

    [Fact]
    public void The_price_is_the_base_price_times_the_service_level_and_zone_factors()
    {
        Tariffs
            .Single(t => t.Covers(ServiceLevel.Standard, TariffZone.Local, 2m))
            .Price.Should()
            .Be(Money.Eur(5.00m));
        Tariffs
            .Single(t => t.Covers(ServiceLevel.Express, TariffZone.International, 25m))
            .Price.Should()
            .Be(Money.Eur(49.28m));
    }
}
