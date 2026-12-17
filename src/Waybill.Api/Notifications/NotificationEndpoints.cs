using Microsoft.AspNetCore.Http.HttpResults;
using Waybill.Application.Notifications;
using Waybill.Domain.Common;

namespace Waybill.Api.Notifications;

internal static class NotificationEndpoints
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
