using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Waybill.Api.Common;
using Waybill.Application.Shipments;
using Waybill.Domain.Common;
using Waybill.Domain.Shipments;
using MissingResource = Waybill.Domain.Common.NotFound;

namespace Waybill.Api.Shipments;

internal static class ShipmentEndpoints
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
            shipments.MapPost("/{id:guid}/cancel", CancelAsync).WithName("CancelShipment");
        }
    }

    /// <summary>
    /// O3. Asynchronous by contract in every stage: 202 with the current status, which clients poll
    /// with O2. In the monolith the status is already final. 503 when Pricing does not answer; nothing
    /// is saved then.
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

    /// <summary>O4.</summary>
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
