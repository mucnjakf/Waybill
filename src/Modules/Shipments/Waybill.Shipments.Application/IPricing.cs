using Waybill.BuildingBlocks.Application;
using Waybill.Pricing.Contracts;
using Waybill.SharedKernel;

namespace Waybill.Shipments.Application;

/// <summary>The Pricing service, as Shipments uses it: through its public contract only.</summary>
public interface IPricing
{
    /// <returns>The price, or a <see cref="RuleViolation"/> when no tariff covers the shipment.</returns>
    /// <exception cref="ServiceUnavailableException">Pricing did not answer in time.</exception>
    Task<Result<Money>> QuoteAsync(QuoteShipment request, CancellationToken cancellationToken);
}
