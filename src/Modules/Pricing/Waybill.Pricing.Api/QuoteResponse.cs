using Waybill.BuildingBlocks.Api;
using Waybill.Pricing.Domain;
using Waybill.SharedKernel;

namespace Waybill.Pricing.Api;

public sealed record QuoteResponse(
    TariffZone Zone,
    ServiceLevel ServiceLevel,
    IReadOnlyList<QuoteLineResponse> Lines,
    MoneyDto Total
)
{
    public static QuoteResponse From(Quote quote) =>
        new(
            quote.Zone,
            quote.ServiceLevel,
            [
                .. quote.Lines.Select(line => new QuoteLineResponse(
                    line.Description,
                    MoneyDto.From(line.Amount)
                )),
            ],
            MoneyDto.From(quote.Total)
        );
}
