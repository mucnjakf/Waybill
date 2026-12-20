namespace Waybill.ExternalSystems.Notifications;

public sealed record MessageRequest(
    string Channel,
    string Recipient,
    string Template,
    string TrackingNumber,
    string? PickupCode
);
