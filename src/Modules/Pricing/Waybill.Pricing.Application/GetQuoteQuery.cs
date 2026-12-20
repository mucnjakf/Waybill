using Waybill.Pricing.Domain;
using Waybill.SharedKernel;

namespace Waybill.Pricing.Application;

public sealed record GetQuoteQuery
{
    public required RouteEndpoint From { get; init; }

    public required RouteEndpoint To { get; init; }

    public required ServiceLevel ServiceLevel { get; init; }

    public required IReadOnlyList<ParcelSpec> Parcels { get; init; }

    public required bool ToLocker { get; init; }
}
