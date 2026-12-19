using Waybill.Domain.Common;
using Waybill.Pricing.Contracts;

namespace Waybill.Application.Shipments;

/// <summary>The Pricing service, as booking uses it: through its public contract only.</summary>
public interface IPricing
{
    /// <returns>The price, or a <see cref="RuleViolation"/> when no tariff covers the shipment.</returns>
    /// <exception cref="PricingUnavailableException">The service did not answer in time.</exception>
    Task<Result<Money>> QuoteAsync(QuoteShipment request, CancellationToken cancellationToken);
}
