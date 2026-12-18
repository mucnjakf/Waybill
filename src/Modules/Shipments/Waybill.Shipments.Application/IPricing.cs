using Waybill.Pricing.Contracts;
using Waybill.SharedKernel;

namespace Waybill.Shipments.Application;

/// <summary>The Pricing module, as Shipments uses it: through its public contract only.</summary>
public interface IPricing
{
    Task<Result<ShipmentQuote>> QuoteAsync(
        QuoteShipment request,
        CancellationToken cancellationToken
    );
}
