using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Waybill.BuildingBlocks.Api;
using Waybill.Pricing.Application;
using Waybill.Pricing.Contracts;
using Waybill.Pricing.Domain;
using Waybill.SharedKernel;

namespace Waybill.Pricing.Api;

/// <summary>What Pricing offers to the other services. The gateway does not route it.</summary>
public static class InternalPricingEndpoints
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapInternalPricingEndpoints() =>
            app.MapPost("/internal/quotes", QuoteShipmentAsync)
                .WithName("QuoteShipment")
                .WithTags("Internal");
    }

    private static async Task<
        Results<Ok<ShipmentQuote>, ValidationProblem, UnprocessableEntity<ProblemDetails>>
    > QuoteShipmentAsync(
        QuoteShipment request,
        GetQuote getQuote,
        CancellationToken cancellationToken
    )
    {
        var errors = new RequestErrors();
        if (ToQuoteRequest(request).ToQuery(errors) is not { } query)
        {
            return ApiResults.Invalid(errors);
        }

        return await getQuote.ExecuteAsync(query, cancellationToken) switch
        {
            Quote quote => TypedResults.Ok(
                new ShipmentQuote(quote.Total.Amount, quote.Total.Currency)
            ),
            RuleViolation violation => ApiResults.Unprocessable(violation),
        };
    }

    private static QuoteRequest ToQuoteRequest(QuoteShipment request) =>
        new(
            new RouteEndpointDto(request.From.PostalCode, request.From.Country),
            new RouteEndpointDto(request.To.PostalCode, request.To.Country),
            request.ServiceLevel,
            [
                .. request.Parcels.Select(parcel => new QuoteParcelDto(
                    parcel.WeightKg,
                    parcel.LengthCm,
                    parcel.WidthCm,
                    parcel.HeightCm
                )),
            ],
            request.ToLocker
        );
}
