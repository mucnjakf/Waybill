using Waybill.Api.Common;
using Waybill.Domain.Common;
using Waybill.Domain.Pricing;

namespace Waybill.Api.Pricing;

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
