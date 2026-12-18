using Waybill.Application.Tests.Fakes;
using Waybill.Application.Tests.Support;
using Waybill.Pricing.Application;
using Waybill.Pricing.Contracts;
using Waybill.SharedKernel;

namespace Waybill.Application.Tests.Pricing;

public sealed class QuoteShipmentHandlerTests
{
    private static readonly RoutePoint Zagreb = new(
        PostalCode.From("10000"),
        CountryCode.From("HR")
    );

    private static readonly RoutePoint Split = new(
        PostalCode.From("21000"),
        CountryCode.From("HR")
    );

    private readonly QuoteShipmentHandler _handler = new(new GetQuote(new InMemoryTariffs()));

    [Fact]
    public async Task A_shipment_is_quoted_the_total_of_its_parcels()
    {
        var quote = (
            await _handler.HandleAsync(
                new QuoteShipment(
                    Zagreb,
                    Split,
                    ServiceLevel.Standard,
                    [
                        new ParcelMeasurements(0.5m, 20, 15, 5),
                        new ParcelMeasurements(4m, 40, 30, 20),
                    ]
                ),
                TestContext.Current.CancellationToken
            )
        ).ShouldSucceed();

        quote.Total.Should().Be(Money.Eur(12.00m));
    }

    [Fact]
    public async Task A_parcel_pricing_cannot_accept_is_refused() =>
        (
            await _handler.HandleAsync(
                new QuoteShipment(
                    Zagreb,
                    Split,
                    ServiceLevel.Standard,
                    [new ParcelMeasurements(2m, 20, 15, 5), new ParcelMeasurements(2m, 0, 15, 5)]
                ),
                TestContext.Current.CancellationToken
            )
        )
            .ShouldBeRefused()
            .Reason.Should()
            .Contain("side");
}
