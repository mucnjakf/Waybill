using Waybill.SharedKernel;

namespace Waybill.Pricing.Contracts;

/// <summary>
/// Asks Pricing for the price of a shipment. Answered with a <see cref="Result{T}"/> of
/// <see cref="ShipmentQuote"/>, or a <see cref="RuleViolation"/> when no tariff covers it.
/// </summary>
public sealed record QuoteShipment(
    RoutePoint From,
    RoutePoint To,
    ServiceLevel ServiceLevel,
    IReadOnlyList<ParcelMeasurements> Parcels,
    bool ToLocker = false
);
