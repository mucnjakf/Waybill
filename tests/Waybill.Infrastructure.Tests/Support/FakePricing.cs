using Waybill.Pricing.Contracts;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;

namespace Waybill.Infrastructure.Tests.Support;

/// <summary>Stands in for the Pricing service: the same price for every shipment.</summary>
internal sealed class FakePricing : IPricing
{
    public Task<Result<Money>> QuoteAsync(
        QuoteShipment request,
        CancellationToken cancellationToken
    ) => Task.FromResult<Result<Money>>(Money.Eur(6.00m));
}
