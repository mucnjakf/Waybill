using Waybill.Notifications.Domain;
using Waybill.SharedKernel;

namespace Waybill.Notifications.Application;

/// <summary>What the notification provider is asked to send.</summary>
public sealed record NotificationMessage(
    NotificationChannel Channel,
    string Recipient,
    NotificationTemplate Template,
    TrackingNumber TrackingNumber
);
