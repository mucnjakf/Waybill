using Waybill.Domain.Common;
using Waybill.Domain.Notifications;

namespace Waybill.Application.Notifications;

/// <summary>What the notification provider is asked to send.</summary>
public sealed record NotificationMessage(
    NotificationChannel Channel,
    string Recipient,
    NotificationTemplate Template,
    TrackingNumber TrackingNumber
);
