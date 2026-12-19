using Waybill.BuildingBlocks.Application;
using Waybill.Pricing.Contracts;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;

namespace Waybill.Api.Tests.Support;

/// <summary>
/// Quotes the same price for every shipment except for two weights, so a test can provoke a declined
/// payment or an unavailable Pricing service without shared state.
/// </summary>
public sealed class FakePricing : IPricing
{
    public const decimal DeclinedWeightKg = 12.5m;

    public const decimal UnavailableWeightKg = 13.5m;

    public Task<Result<Money>> QuoteAsync(
        QuoteShipment request,
        CancellationToken cancellationToken
    ) =>
        Task.FromResult<Result<Money>>(
            request.Parcels[0].WeightKg switch
            {
                DeclinedWeightKg => Money.Eur(FakePaymentProvider.DeclinedAmount),
                UnavailableWeightKg => throw new ServiceUnavailableException(
                    "Pricing",
                    new TimeoutException()
                ),
                _ => Money.Eur(6.00m),
            }
        );
}
