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
        ParcelSpec[] parcels = [Spec(0.5m, 20, 15, 5), Spec(4m, 40, 30, 20)];

        var quote = PriceCalculator
            .Calculate(Tariffs, ServiceLevel.Standard, TariffZone.Regional, parcels)
            .ShouldSucceed();

        quote.Lines.Should().HaveCount(2);
        quote.Lines.Select(line => line.Amount).Should().Equal(Money.Eur(4.20m), Money.Eur(7.80m));
        quote.Total.Should().Be(Money.Eur(12.00m));
        quote.Zone.Should().Be(TariffZone.Regional);
    }

    [Fact]
    public void A_parcel_no_tariff_covers_is_refused()
    {
        ParcelSpec[] parcels = [Spec(20m, 40, 30, 20)];
        var withoutHeaviestBand = Tariffs
            .Where(t => t.MaxWeightKg < TariffCatalog.MaxParcelWeightKg)
            .ToList();

        PriceCalculator
            .Calculate(withoutHeaviestBand, ServiceLevel.Standard, TariffZone.Local, parcels)
            .ShouldBeRefused()
            .Reason.Should()
            .Contain("20");
    }

    [Fact]
    public void A_quote_without_parcels_is_refused() =>
        PriceCalculator
            .Calculate(Tariffs, ServiceLevel.Standard, TariffZone.Local, [])
            .ShouldBeRefused();

    private static ParcelSpec Spec(decimal weightKg, int lengthCm, int widthCm, int heightCm) =>
        ParcelSpec.Create(weightKg, lengthCm, widthCm, heightCm).ShouldSucceed();
}
