using Waybill.Domain.Common;

namespace Waybill.Domain.Notifications;

/// <summary>
/// Where Notifications writes to about one shipment. Kept from the shipment's confirmation, so that
/// later milestones need nothing from Shipments.
/// </summary>
public sealed class ShipmentContacts
{
    private ShipmentContacts() { }

    public required ShipmentId ShipmentId { get; init; }

    public required string SenderEmail { get; init; }

    public required string RecipientEmail { get; init; }

    public required string RecipientPhone { get; init; }

    public static ShipmentContacts Record(
        ShipmentId shipmentId,
        string senderEmail,
        string recipientEmail,
        string recipientPhone
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(senderEmail);
        ArgumentException.ThrowIfNullOrWhiteSpace(recipientEmail);
        ArgumentException.ThrowIfNullOrWhiteSpace(recipientPhone);
        return new ShipmentContacts
        {
            ShipmentId = shipmentId,
            SenderEmail = senderEmail,
            RecipientEmail = recipientEmail,
            RecipientPhone = recipientPhone,
        };
    }
}
