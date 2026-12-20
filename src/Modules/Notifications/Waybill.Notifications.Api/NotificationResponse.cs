using Waybill.Notifications.Domain;

namespace Waybill.Notifications.Api;

public sealed record NotificationResponse(
    Guid Id,
    NotificationChannel Channel,
    string Recipient,
    NotificationTemplate Template,
    NotificationStatus Status,
    DateTimeOffset CreatedAt,
    string? Error,
    string? PickupCode
)
{
    public static NotificationResponse From(Notification notification) =>
        new(
            notification.Id.Value,
            notification.Channel,
            notification.Recipient,
            notification.Template,
            notification.Status,
            notification.CreatedAt,
            notification.Error,
            notification.PickupCode
        );
}
