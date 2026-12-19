namespace Waybill.Infrastructure.Notifications.Providers;

internal sealed record MessageRequest(
    string Channel,
    string Recipient,
    string Template,
    string TrackingNumber
);
