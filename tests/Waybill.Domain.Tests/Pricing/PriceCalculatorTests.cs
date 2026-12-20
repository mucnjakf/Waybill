using Waybill.Domain.Tests.Support;
using Waybill.Pricing.Domain;
using Waybill.SharedKernel;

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
    public void An_oversized_parcel_has_a_surcharge_of_25_percent_of_its_own_price()
    {
        ParcelSpec[] parcels = [Spec(0.5m, 120, 15, 5), Spec(4m, 40, 30, 20)];

        var quote = PriceCalculator
            .Calculate(Tariffs, ServiceLevel.Economy, TariffZone.Local, parcels)
            .ShouldSucceed();

        quote
            .Lines.Select(line => line.Amount)
            .Should()
            .Equal(Money.Eur(2.98m), Money.Eur(0.75m), Money.Eur(5.53m));
        quote.Total.Should().Be(Money.Eur(9.26m));
    }

    [Theory]
    [InlineData(100, 100, 100, false)]
    [InlineData(101, 1, 1, true)]
    [InlineData(1, 101, 1, true)]
    [InlineData(1, 1, 101, true)]
    public void A_parcel_is_oversized_when_any_side_is_over_100_cm(
        int lengthCm,
        int widthCm,
        int heightCm,
        bool expected
    ) => Spec(1m, lengthCm, widthCm, heightCm).IsOversized.Should().Be(expected);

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
