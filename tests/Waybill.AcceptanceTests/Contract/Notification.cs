namespace Waybill.AcceptanceTests.Contract;

public sealed record Notification(
    Guid Id,
    NotificationChannel Channel,
    string Recipient,
    NotificationTemplate Template,
    NotificationStatus Status,
    DateTimeOffset CreatedAt,
    string? Error,
    string? PickupCode
);
