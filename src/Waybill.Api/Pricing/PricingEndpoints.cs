using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Waybill.Api.Common;
using Waybill.Application.Pricing;
using Waybill.Domain.Common;
using Waybill.Domain.Pricing;

namespace Waybill.Api.Pricing;

internal static class PricingEndpoints
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapPricingEndpoints()
        {
            var pricing = app.MapGroup("/api/pricing").WithTags("Pricing");
            pricing.MapPost("/quotes", QuoteAsync).WithName("GetQuote");
            pricing.MapGet("/tariffs", ListTariffsAsync).WithName("ListTariffs");
        }
    }

    /// <summary>O5.</summary>
    private static async Task<
        Results<Ok<QuoteResponse>, ValidationProblem, UnprocessableEntity<ProblemDetails>>
    > QuoteAsync(QuoteRequest request, GetQuote getQuote, CancellationToken cancellationToken)
    {
        var errors = new RequestErrors();
        if (request.ToQuery(errors) is not { } query)
        {
            return ApiResults.Invalid(errors);
        }

        return await getQuote.ExecuteAsync(query, cancellationToken) switch
        {
            Quote quote => TypedResults.Ok(QuoteResponse.From(quote)),
            RuleViolation violation => ApiResults.Unprocessable(violation),
        };
    }

    /// <summary>O6.</summary>
    private static async Task<Ok<IReadOnlyList<TariffResponse>>> ListTariffsAsync(
        ListTariffs listTariffs,
        CancellationToken cancellationToken
    ) =>
        TypedResults.Ok<IReadOnlyList<TariffResponse>>([
            .. (await listTariffs.ExecuteAsync(cancellationToken)).Select(TariffResponse.From),
        ]);
}
