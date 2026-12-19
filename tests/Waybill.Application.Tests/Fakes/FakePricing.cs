using Waybill.Pricing.Contracts;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;

namespace Waybill.Application.Tests.Fakes;

/// <summary>Quotes the same price for every shipment, unless a test sets another answer.</summary>
internal sealed class FakePricing : IPricing
{
    public List<QuoteShipment> Requests { get; } = [];

    public Func<Result<Money>> Answer { get; set; } = () => Money.Eur(6.00m);

    public Task<Result<Money>> QuoteAsync(
        QuoteShipment request,
        CancellationToken cancellationToken
    )
    {
        Requests.Add(request);
        return Task.FromResult(Answer());
    }
}
