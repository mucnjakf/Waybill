using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using Waybill.Notifications.Application;
using Waybill.SharedKernel;

namespace Waybill.Notifications.Api;

public static class NotificationEndpoints
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapNotificationEndpoints()
        {
            var notifications = app.MapGroup("/api/notifications").WithTags("Notifications");
            notifications.MapGet("/", ListAsync).WithName("ListNotifications");
        }
    }

    /// <summary>O11: the notifications of a shipment; an unknown shipment simply has none.</summary>
    private static async Task<Ok<IReadOnlyList<NotificationResponse>>> ListAsync(
        Guid shipmentId,
        ListNotifications listNotifications,
        CancellationToken cancellationToken
    ) =>
        TypedResults.Ok<IReadOnlyList<NotificationResponse>>([
            .. (
                await listNotifications.ExecuteAsync(ShipmentId.From(shipmentId), cancellationToken)
            ).Select(NotificationResponse.From),
        ]);
}
