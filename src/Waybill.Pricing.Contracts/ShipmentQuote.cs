using Waybill.Domain.Common;

namespace Waybill.Pricing.Contracts;

/// <summary>The price Pricing quoted for a shipment.</summary>
public sealed record ShipmentQuote(decimal Amount, Currency Currency);
