using Microsoft.Extensions.Options;
using Waybill.ExternalSystems.Simulation;

namespace Waybill.ExternalSystems.Payments;

/// <summary>
/// The simulated payment provider. It keeps no state: the reference is derived from the shipment, so
/// authorising twice gives the same reference, and capture and void accept any reference it could have
/// issued, including those of shipments that were seeded rather than booked.
/// </summary>
internal static class PaymentEndpoints
{
    public const string ReferencePrefix = "AUTH-";

    public const string Currency = "EUR";

    extension(IEndpointRouteBuilder app)
    {
        public void MapPaymentEndpoints()
        {
            var payments = app.MapGroup("/payments/authorizations").WithTags("Payment provider");
            payments.MapPost("/", AuthorizeAsync);
            payments.MapPost("/{reference}/capture", CaptureAsync);
            payments.MapPost("/{reference}/void", VoidAsync);
        }
    }

    private static async Task<IResult> AuthorizeAsync(
        AuthorizationRequest request,
        [FromKeyedServices(SimulatedProviders.Payments)] ProviderSimulator simulator,
        IOptions<PaymentRules> rules,
        CancellationToken cancellationToken
    )
    {
        if (await simulator.ShouldFailAsync(cancellationToken))
        {
            return SimulatedFailure.Response(simulator);
        }

        if (request.Amount <= 0m || request.Currency != Currency)
        {
            return TypedResults.BadRequest();
        }

        return request.Amount > rules.Value.DeclineAboveAmount
            ? TypedResults.UnprocessableEntity(new AuthorizationDeclined(rules.Value.DeclineReason))
            : TypedResults.Ok(
                new AuthorizationApproved($"{ReferencePrefix}{request.ShipmentId:N}")
            );
    }

    private static async Task<IResult> CaptureAsync(
        string reference,
        CaptureRequest request,
        [FromKeyedServices(SimulatedProviders.Payments)] ProviderSimulator simulator,
        CancellationToken cancellationToken
    )
    {
        if (await simulator.ShouldFailAsync(cancellationToken))
        {
            return SimulatedFailure.Response(simulator);
        }

        return IsReference(reference) && request.Amount > 0m && request.Currency == Currency
            ? TypedResults.NoContent()
            : TypedResults.NotFound();
    }

    private static async Task<IResult> VoidAsync(
        string reference,
        [FromKeyedServices(SimulatedProviders.Payments)] ProviderSimulator simulator,
        CancellationToken cancellationToken
    )
    {
        if (await simulator.ShouldFailAsync(cancellationToken))
        {
            return SimulatedFailure.Response(simulator);
        }

        return IsReference(reference) ? TypedResults.NoContent() : TypedResults.NotFound();
    }

    private static bool IsReference(string reference) =>
        reference.StartsWith(ReferencePrefix, StringComparison.Ordinal)
        && Guid.TryParseExact(reference[ReferencePrefix.Length..], "N", out _);
}
