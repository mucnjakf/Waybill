using Waybill.Domain.Common;
using Waybill.Domain.Pricing;

namespace Waybill.Application.Pricing;

public sealed record GetQuoteQuery
{
    public required RouteEndpoint From { get; init; }

    public required RouteEndpoint To { get; init; }

    public required ServiceLevel ServiceLevel { get; init; }

    public required IReadOnlyList<ParcelSpec> Parcels { get; init; }

    public required bool ToLocker { get; init; }
}
