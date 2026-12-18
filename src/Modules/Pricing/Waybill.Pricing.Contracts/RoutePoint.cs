using Waybill.SharedKernel;

namespace Waybill.Pricing.Contracts;

/// <summary>Where a shipment is picked up or delivered, as far as its price is concerned.</summary>
public sealed record RoutePoint(PostalCode PostalCode, CountryCode Country);
