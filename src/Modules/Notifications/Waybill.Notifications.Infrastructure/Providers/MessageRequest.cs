namespace Waybill.Notifications.Infrastructure.Providers;

internal sealed record MessageRequest(
    string Channel,
    string Recipient,
    string Template,
    string TrackingNumber,
    string? PickupCode
);
