using Waybill.Application.Shipments;
using Waybill.Domain.Common;
using Waybill.Pricing.Contracts;

namespace Waybill.Infrastructure.Tests.Support;

internal sealed class FakePricing : IPricing
{
    public Task<Result<Money>> QuoteAsync(
        QuoteShipment request,
        CancellationToken cancellationToken
    ) => Task.FromResult<Result<Money>>(Money.Eur(6.00m));
}
