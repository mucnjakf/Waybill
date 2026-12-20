using Waybill.Domain.Common;
using Waybill.Domain.Pricing;

namespace Waybill.Application.Pricing;

/// <summary>O5: prices a route, a service level and a set of parcels with the current tariffs.</summary>
public sealed class GetQuote(ITariffRepository tariffs)
{
    public async Task<Result<Quote>> ExecuteAsync(
        GetQuoteQuery query,
        CancellationToken cancellationToken
    )
    {
        var zone = TariffZones.Between(query.From, query.To);
        var tariffTable = await tariffs.ListAsync(cancellationToken);
        return PriceCalculator.Calculate(
            tariffTable,
            query.ServiceLevel,
            zone,
            query.Parcels,
            query.ToLocker
        );
    }
}
