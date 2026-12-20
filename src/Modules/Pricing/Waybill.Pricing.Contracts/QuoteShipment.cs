using Waybill.SharedKernel;

namespace Waybill.Pricing.Contracts;

/// <summary>
/// Asks Pricing for the price of a shipment, with <c>POST /internal/quotes</c>. Answered with a
/// <see cref="ShipmentQuote"/>, or with 422 and the reason when no tariff covers the shipment.
/// </summary>
public sealed record QuoteShipment(
    RoutePoint From,
    RoutePoint To,
    ServiceLevel ServiceLevel,
    IReadOnlyList<ParcelMeasurements> Parcels,
    bool ToLocker = false
);
