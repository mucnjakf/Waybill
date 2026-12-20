using Waybill.Pricing.Contracts;
using Waybill.Pricing.Domain;
using Waybill.SharedKernel;

namespace Waybill.Pricing.Application;

/// <summary>Answers another module's <see cref="QuoteShipment"/> request with the current tariffs.</summary>
public sealed class QuoteShipmentHandler(GetQuote getQuote)
{
    public async Task<Result<ShipmentQuote>> HandleAsync(
        QuoteShipment request,
        CancellationToken cancellationToken
    ) =>
        request
            .Parcels.Select(parcel =>
                ParcelSpec.Create(parcel.WeightKg, parcel.LengthCm, parcel.WidthCm, parcel.HeightCm)
            )
            .AllOrFirstRefusal() switch
        {
            IReadOnlyList<ParcelSpec> parcels => await QuoteAsync(
                request,
                parcels,
                cancellationToken
            ),
            RuleViolation violation => violation,
        };

    private async Task<Result<ShipmentQuote>> QuoteAsync(
        QuoteShipment request,
        IReadOnlyList<ParcelSpec> parcels,
        CancellationToken cancellationToken
    ) =>
        await getQuote.ExecuteAsync(
            new GetQuoteQuery
            {
                From = new RouteEndpoint(request.From.PostalCode, request.From.Country),
                To = new RouteEndpoint(request.To.PostalCode, request.To.Country),
                ServiceLevel = request.ServiceLevel,
                Parcels = parcels,
                ToLocker = request.ToLocker,
            },
            cancellationToken
        ) switch
        {
            Quote quote => new ShipmentQuote(quote.Total),
            RuleViolation violation => violation,
        };
}
