using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Waybill.BuildingBlocks.Api;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;
using Waybill.Shipments.Domain;
using MissingResource = Waybill.SharedKernel.NotFound;

namespace Waybill.Shipments.Api;

public static class ShipmentEndpoints
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapShipmentEndpoints()
        {
            var shipments = app.MapGroup("/api/shipments").WithTags("Shipments");
            shipments
                .MapPost("/", BookAsync)
                .WithName("BookShipment")
                .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
            shipments.MapGet("/{id:guid}", GetAsync).WithName("GetShipment");
            shipments
                .MapPost("/{id:guid}/redirect", RedirectAsync)
                .WithName("RedirectShipment")
                .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
            shipments
                .MapPost("/{id:guid}/cancel", CancelAsync)
                .WithName("CancelShipment")
                .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
        }
    }

    /// <summary>
    /// O3. Asynchronous by contract in every stage: 202 with the current status, which clients poll
    /// with O2. The booking goes on after the response: the shipment is still pending. 503 when Pricing
    /// or Delivery does not answer; nothing is saved then.
    /// </summary>
    private static async Task<
        Results<Accepted<ShipmentResponse>, ValidationProblem, UnprocessableEntity<ProblemDetails>>
    > BookAsync(
        BookShipmentRequest request,
        BookShipment bookShipment,
        CancellationToken cancellationToken
    )
    {
        var errors = new RequestErrors();
        if (request.ToCommand(errors) is not { } command)
        {
            return ApiResults.Invalid(errors);
        }

        return await bookShipment.ExecuteAsync(command, cancellationToken) switch
        {
            Shipment shipment => TypedResults.Accepted(
                $"/api/shipments/{shipment.Id}",
                ShipmentResponse.From(shipment)
            ),
            RuleViolation violation => ApiResults.Unprocessable(violation),
        };
    }

    /// <summary>O2.</summary>
    private static async Task<Results<Ok<ShipmentResponse>, NotFound<ProblemDetails>>> GetAsync(
        Guid id,
        GetShipment getShipment,
        CancellationToken cancellationToken
    ) =>
        await getShipment.ExecuteAsync(ShipmentId.From(id), cancellationToken) is { } shipment
            ? TypedResults.Ok(ShipmentResponse.From(shipment))
            : ApiResults.NotFound("Shipment", id.ToString());

    /// <summary>
    /// F2. 503 when Delivery does not answer; the shipment is then unchanged and the request can be
    /// repeated.
    /// </summary>
    private static async Task<
        Results<
            Ok<ShipmentResponse>,
            ValidationProblem,
            NotFound<ProblemDetails>,
            Conflict<ProblemDetails>
        >
    > RedirectAsync(
        Guid id,
        RedirectShipmentRequest request,
        RedirectShipment redirectShipment,
        CancellationToken cancellationToken
    )
    {
        var errors = new RequestErrors();
        if (request.ToAddress(errors) is not { } address)
        {
            return ApiResults.Invalid(errors);
        }

        return await redirectShipment.ExecuteAsync(
            ShipmentId.From(id),
            address,
            cancellationToken
        ) switch
        {
            Shipment shipment => TypedResults.Ok(ShipmentResponse.From(shipment)),
            MissingResource notFound => ApiResults.NotFound(notFound),
            RuleViolation violation => ApiResults.Conflict(violation),
        };
    }

    /// <summary>
    /// O4. 503 when Delivery does not answer; the shipment is then unchanged and the request can be
    /// repeated.
    /// </summary>
    private static async Task<
        Results<Ok<ShipmentResponse>, NotFound<ProblemDetails>, Conflict<ProblemDetails>>
    > CancelAsync(Guid id, CancelShipment cancelShipment, CancellationToken cancellationToken) =>
        await cancelShipment.ExecuteAsync(ShipmentId.From(id), cancellationToken) switch
        {
            Shipment shipment => TypedResults.Ok(ShipmentResponse.From(shipment)),
            MissingResource notFound => ApiResults.NotFound(notFound),
            RuleViolation violation => ApiResults.Conflict(violation),
        };
}
