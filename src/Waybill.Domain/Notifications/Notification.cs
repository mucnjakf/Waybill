using Waybill.Domain.Common;

namespace Waybill.Domain.Notifications;

/// <summary>
/// A message sent to a sender or a recipient through the external notification provider. Created only
/// through <see cref="Sent"/> or <see cref="Failed"/>, so a sent message always has the provider's
/// message identifier and a failed one always has an error.
/// </summary>
public sealed class Notification
{
    private Notification() { }

    public required NotificationId Id { get; init; }

    public required ShipmentId ShipmentId { get; init; }

    public required NotificationChannel Channel { get; init; }

    public required string Recipient { get; init; }

    public required NotificationTemplate Template { get; init; }

    public required NotificationStatus Status { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public string? ProviderMessageId { get; private init; }

    public string? Error { get; private init; }

    /// <summary>The code the message told the recipient, to collect the parcels from a locker.</summary>
    public string? PickupCode { get; private init; }

    public static Notification Sent(
        ShipmentId shipmentId,
        NotificationChannel channel,
        string recipient,
        NotificationTemplate template,
        string providerMessageId,
        DateTimeOffset now,
        string? pickupCode = null
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipient);
        ArgumentException.ThrowIfNullOrWhiteSpace(providerMessageId);
        return new Notification
        {
            Id = NotificationId.New(now),
            ShipmentId = shipmentId,
            Channel = channel,
            Recipient = recipient,
            Template = template,
            Status = NotificationStatus.Sent,
            CreatedAt = now,
            PickupCode = pickupCode,
            ProviderMessageId = providerMessageId,
        };
    }

    public static Notification Failed(
        ShipmentId shipmentId,
        NotificationChannel channel,
        string recipient,
        NotificationTemplate template,
        string error,
        DateTimeOffset now,
        string? pickupCode = null
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recipient);
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        return new Notification
        {
            Id = NotificationId.New(now),
            ShipmentId = shipmentId,
            Channel = channel,
            Recipient = recipient,
            Template = template,
            Status = NotificationStatus.Failed,
            CreatedAt = now,
            PickupCode = pickupCode,
            Error = error,
        };
    }
}
