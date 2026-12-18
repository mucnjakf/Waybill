using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Waybill.BuildingBlocks.Api;
using Waybill.SharedKernel;
using Waybill.Tracking.Application;

namespace Waybill.Tracking.Api;

public static class TrackingEndpoints
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapTrackingEndpoints()
        {
            var tracking = app.MapGroup("/api/tracking").WithTags("Tracking");
            tracking.MapGet("/{trackingNumber}", GetTimelineAsync).WithName("GetTrackingTimeline");
        }
    }

    /// <summary>O1, the hot path.</summary>
    private static async Task<
        Results<Ok<TrackingTimelineResponse>, ValidationProblem, NotFound<ProblemDetails>>
    > GetTimelineAsync(
        string trackingNumber,
        GetTrackingTimeline getTrackingTimeline,
        CancellationToken cancellationToken
    )
    {
        var errors = new RequestErrors();
        if (errors.Valid("trackingNumber", TrackingNumber.Create(trackingNumber)) is not { } valid)
        {
            return ApiResults.Invalid(errors);
        }

        return await getTrackingTimeline.ExecuteAsync(valid, cancellationToken) is { } timeline
            ? TypedResults.Ok(TrackingTimelineResponse.From(timeline))
            : ApiResults.NotFound("Tracking number", trackingNumber);
    }
}
