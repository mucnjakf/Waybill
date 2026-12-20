namespace Waybill.Infrastructure.Providers.Notifications;

internal sealed record MessageRequest(
    string Channel,
    string Recipient,
    string Template,
    string TrackingNumber,
    string? PickupCode
);
