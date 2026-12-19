using Waybill.Domain.Common;

namespace Waybill.Domain.Pricing;

/// <summary>One end of a priced route: where a parcel is picked up or delivered.</summary>
public sealed record RouteEndpoint(PostalCode PostalCode, CountryCode Country);
