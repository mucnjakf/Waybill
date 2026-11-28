using Waybill.Domain.Common;
using Waybill.Domain.Pricing;
using Waybill.Domain.Tests.Support;

namespace Waybill.Domain.Tests.Pricing;

public sealed class PriceCalculatorTests
{
    private static readonly IReadOnlyList<Tariff> Tariffs = TariffCatalog.Default();

    [Fact]
    public void A_quote_has_one_line_per_parcel_and_their_sum_as_total()
    {
        ParcelSpec[] parcels = [new(0.5m, 20, 15, 5), new(4m, 40, 30, 20)];

        var quote = PriceCalculator
            .Calculate(Tariffs, ServiceLevel.Standard, TariffZone.Regional, parcels)
            .ShouldSucceed();

        quote.Lines.Should().HaveCount(2);
        quote.Lines.Select(line => line.Amount).Should().Equal(Money.Eur(4.20m), Money.Eur(7.80m));
        quote.Total.Should().Be(Money.Eur(12.00m));
        quote.Zone.Should().Be(TariffZone.Regional);
    }

    [Fact]
    public void A_parcel_heavier_than_any_tariff_is_refused()
    {
        ParcelSpec[] parcels = [new(31m, 40, 30, 20)];

        PriceCalculator
            .Calculate(Tariffs, ServiceLevel.Standard, TariffZone.Local, parcels)
            .ShouldBeRefused()
            .Reason.Should()
            .Contain("31");
    }

    [Fact]
    public void A_quote_without_parcels_is_refused() =>
        PriceCalculator
            .Calculate(Tariffs, ServiceLevel.Standard, TariffZone.Local, [])
            .ShouldBeRefused();
}
