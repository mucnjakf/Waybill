using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Waybill.Application.Shipments;
using Waybill.Domain.Common;
using Waybill.Pricing.Contracts;

namespace Waybill.Infrastructure.Providers.Pricing;

/// <summary>
/// The Pricing service's internal HTTP API: <c>POST internal/quotes</c> answers 200 with the price, or
/// 422 with the reason of the refusal. Any other answer, and any transport error or time-out, is a
/// <see cref="PricingUnavailableException"/>.
/// </summary>
internal sealed class PricingClient(HttpClient httpClient) : IPricing
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public async Task<Result<Money>> QuoteAsync(
        QuoteShipment request,
        CancellationToken cancellationToken
    )
    {
        try
        {
            using var response = await httpClient.PostAsJsonAsync(
                "internal/quotes",
                request,
                Json,
                cancellationToken
            );
            if (response.StatusCode == HttpStatusCode.UnprocessableEntity)
            {
                var problem = await ReadAsync<ProblemDetails>(response, cancellationToken);
                return new RuleViolation(problem.Detail ?? "Pricing refused the shipment.");
            }

            response.EnsureSuccessStatusCode();
            var quote = await ReadAsync<ShipmentQuote>(response, cancellationToken);
            return quote.Currency switch
            {
                Currency.Eur => Money.Eur(quote.Amount),
            };
        }
        catch (Exception exception)
            when (ProviderFailures.IsProviderFailure(exception, cancellationToken))
        {
            throw new PricingUnavailableException(exception);
        }
    }

    private static async Task<T> ReadAsync<T>(
        HttpResponseMessage response,
        CancellationToken cancellationToken
    )
        where T : class =>
        await response.Content.ReadFromJsonAsync<T>(Json, cancellationToken)
        ?? throw new InvalidDataException($"Pricing sent no {typeof(T).Name}.");
}
