using Waybill.Domain.Common;
using Waybill.Domain.Notifications;

namespace Waybill.Application.Notifications;

/// <summary>What the notification provider is asked to send.</summary>
/// <param name="Channel">How the message is sent.</param>
/// <param name="Recipient">The e-mail address or phone number.</param>
/// <param name="Template">The text of the message.</param>
/// <param name="TrackingNumber">The shipment it is about.</param>
/// <param name="PickupCode">The code for the locker, in the one message that tells it.</param>
public sealed record NotificationMessage(
    NotificationChannel Channel,
    string Recipient,
    NotificationTemplate Template,
    TrackingNumber TrackingNumber,
    string? PickupCode = null
);
