using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Waybill.BuildingBlocks.Api;
using Waybill.Delivery.Application;
using Waybill.Delivery.Domain;
using Waybill.SharedKernel;
using MissingResource = Waybill.SharedKernel.NotFound;

namespace Waybill.Delivery.Api;

public static class DeliveryEndpoints
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapDeliveryEndpoints()
        {
            var delivery = app.MapGroup("/api/delivery").WithTags("Delivery");
            delivery.MapGet("/pickup-slots", ListPickupSlotsAsync).WithName("ListPickupSlots");
            delivery
                .MapPost("/shipments/{id:guid}/pickup", ConfirmPickupAsync)
                .WithName("ConfirmPickup");
            delivery
                .MapPost("/shipments/{id:guid}/attempts", RecordAttemptAsync)
                .WithName("RecordDeliveryAttempt");
            delivery
                .MapPost("/shipments/{id:guid}/collection", CollectAsync)
                .WithName("CollectParcels");
        }
    }

    /// <summary>O8: the slots on a date in the area that serves a postal code.</summary>
    private static async Task<
        Results<Ok<IReadOnlyList<PickupSlotResponse>>, ValidationProblem>
    > ListPickupSlotsAsync(
        string postalCode,
        DateOnly date,
        ListPickupSlots listPickupSlots,
        CancellationToken cancellationToken
    )
    {
        var errors = new RequestErrors();
        if (errors.Valid("postalCode", PostalCode.Create(postalCode)) is not { } validPostalCode)
        {
            return ApiResults.Invalid(errors);
        }

        var slots = await listPickupSlots.ExecuteAsync(validPostalCode, date, cancellationToken);
        return TypedResults.Ok<IReadOnlyList<PickupSlotResponse>>([
            .. slots.Select(PickupSlotResponse.From),
        ]);
    }

    /// <summary>O9.</summary>
    private static async Task<
        Results<
            Ok<DeliveryJobResponse>,
            ValidationProblem,
            NotFound<ProblemDetails>,
            Conflict<ProblemDetails>
        >
    > ConfirmPickupAsync(
        Guid id,
        ConfirmPickupRequest request,
        ConfirmPickup confirmPickup,
        CancellationToken cancellationToken
    )
    {
        var errors = new RequestErrors();
        if (request.ToCommand(ShipmentId.From(id), errors) is not { } command)
        {
            return ApiResults.Invalid(errors);
        }

        return Respond(await confirmPickup.ExecuteAsync(command, cancellationToken));
    }

    /// <summary>O10.</summary>
    private static async Task<
        Results<
            Ok<DeliveryJobResponse>,
            ValidationProblem,
            NotFound<ProblemDetails>,
            Conflict<ProblemDetails>
        >
    > RecordAttemptAsync(
        Guid id,
        RecordAttemptRequest request,
        RecordDeliveryAttempt recordDeliveryAttempt,
        CancellationToken cancellationToken
    )
    {
        var errors = new RequestErrors();
        if (request.ToCommand(ShipmentId.From(id), errors) is not { } command)
        {
            return ApiResults.Invalid(errors);
        }

        return Respond(await recordDeliveryAttempt.ExecuteAsync(command, cancellationToken));
    }

    /// <summary>F3: the recipient opens the locker with the pickup code.</summary>
    private static async Task<
        Results<
            Ok<DeliveryJobResponse>,
            ValidationProblem,
            NotFound<ProblemDetails>,
            Conflict<ProblemDetails>
        >
    > CollectAsync(
        Guid id,
        CollectParcelsRequest request,
        CollectParcels collectParcels,
        CancellationToken cancellationToken
    )
    {
        var errors = new RequestErrors();
        if (request.ToPickupCode(errors) is not { } pickupCode)
        {
            return ApiResults.Invalid(errors);
        }

        return Respond(
            await collectParcels.ExecuteAsync(ShipmentId.From(id), pickupCode, cancellationToken)
        );
    }

    private static Results<
        Ok<DeliveryJobResponse>,
        ValidationProblem,
        NotFound<ProblemDetails>,
        Conflict<ProblemDetails>
    > Respond(CommandResult<DeliveryJob> result) =>
        result switch
        {
            DeliveryJob job => TypedResults.Ok(DeliveryJobResponse.From(job)),
            MissingResource notFound => ApiResults.NotFound(notFound),
            RuleViolation violation => ApiResults.Conflict(violation),
        };
}
