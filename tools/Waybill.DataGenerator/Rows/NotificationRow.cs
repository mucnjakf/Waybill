using Waybill.Domain.Notifications;

namespace Waybill.DataGenerator.Rows;

public sealed record NotificationRow(
    Guid Id,
    Guid ShipmentId,
    NotificationChannel Channel,
    string Recipient,
    NotificationTemplate Template,
    NotificationStatus Status,
    DateTimeOffset CreatedAt,
    string ProviderMessageId
);
