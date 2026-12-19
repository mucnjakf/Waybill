using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Waybill.BuildingBlocks.Api;
using Waybill.Delivery.Application;
using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;
using Waybill.SharedKernel;

namespace Waybill.Delivery.Api;

/// <summary>What Delivery offers to the other services. The gateway does not route it.</summary>
public static class InternalDeliveryEndpoints
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapInternalDeliveryEndpoints() =>
            app.MapGet("/internal/pickup-slots/{id:guid}", CheckPickupSlotAsync)
                .WithName("CheckPickupSlot")
                .WithTags("Internal");
    }

    /// <summary>
    /// Whether a pickup slot exists and serves the postal code the parcels are collected from: 204, or
    /// 422 with the reason. Capacity is not checked: it is reserved by <see cref="SchedulePickup"/>.
    /// </summary>
    private static async Task<
        Results<NoContent, ValidationProblem, UnprocessableEntity<ProblemDetails>>
    > CheckPickupSlotAsync(
        Guid id,
        string postalCode,
        PickupScheduler pickupScheduler,
        CancellationToken cancellationToken
    )
    {
        var errors = new RequestErrors();
        if (errors.Valid("postalCode", PostalCode.Create(postalCode)) is not { } validPostalCode)
        {
            return ApiResults.Invalid(errors);
        }

        return await pickupScheduler.FindSlotAsync(
            PickupSlotId.From(id),
            validPostalCode,
            cancellationToken
        ) switch
        {
            PickupSlot => TypedResults.NoContent(),
            RuleViolation violation => ApiResults.Unprocessable(violation),
        };
    }
}
