using Waybill.SharedKernel;

namespace Waybill.Pricing.Domain;

/// <summary>One end of a priced route: where a parcel is picked up or delivered.</summary>
public sealed record RouteEndpoint(PostalCode PostalCode, CountryCode Country);
