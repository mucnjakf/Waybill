using System.Net;
using Waybill.AcceptanceTests.Contract;
using Waybill.AcceptanceTests.Support;

namespace Waybill.AcceptanceTests;

/// <summary>F1: a parcel whose longest side exceeds 100 cm costs 25 % more.</summary>
public sealed class OversizedParcelTests(WaybillSystem system)
{
    private static readonly Parcel OversizedParcel = new(2m, 120, 20, 10);

    private readonly WaybillClient _client = system.CreateClient();

    [Fact]
    public async Task The_surcharge_is_a_quote_line_of_its_own_after_the_line_of_the_parcel()
    {
        var quote = await QuoteAsync(OversizedParcel, TestData.SmallParcel);

        quote
            .Lines.Select(line => line.Amount)
            .Should()
            .Equal(new Money(6.00m, "EUR"), new Money(1.50m, "EUR"), new Money(6.00m, "EUR"));
        quote.Total.Should().Be(new Money(13.50m, "EUR"));
    }

    [Theory]
    [InlineData(100, 20, 10, 1)]
    [InlineData(101, 20, 10, 2)]
    [InlineData(20, 101, 10, 2)]
    [InlineData(20, 10, 101, 2)]
    public async Task Any_side_counts_and_exactly_100_cm_costs_nothing_extra(
        int lengthCm,
        int widthCm,
        int heightCm,
        int expectedLines
    )
    {
        var quote = await QuoteAsync(new Parcel(2m, lengthCm, widthCm, heightCm));

        quote.Lines.Should().HaveCount(expectedLines);
    }

    [Fact]
    public async Task A_booking_is_charged_with_the_surcharge()
    {
        var slot = await _client.FirstSlotAsync(TestData.SenderPostalCode);

        var shipment = await _client.BookAsync(
            TestData.Booking(slot.Id) with
            {
                Parcels = [OversizedParcel],
            }
        );

        shipment.Status.Should().Be(ShipmentStatus.Confirmed);
        shipment.Price.Should().Be(new Money(7.50m, "EUR"));
        var payment = await _client.EventuallyAsync<Payment>(Paths.Payment(shipment.Id), p =>
            p.Status == PaymentStatus.Authorized
        );
        payment.Amount.Should().Be(shipment.Price);
    }

    private async Task<Quote> QuoteAsync(params Parcel[] parcels)
    {
        using var response = await _client.PostAsync(
            Paths.Quotes,
            new QuoteRequest(
                new RouteEndpoint("10000", "HR"),
                new RouteEndpoint("21000", "HR"),
                ServiceLevel.Standard,
                parcels
            )
        );
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return await WaybillClient.ReadAsync<Quote>(response);
    }
}
