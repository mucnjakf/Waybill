namespace Waybill.Shipments.Contracts;

/// <summary>
/// How the parties of a shipment are reached: only what other contexts write to, not the parties'
/// names or addresses.
/// </summary>
public sealed record ContactDetails(
    string SenderEmail,
    string RecipientEmail,
    string RecipientPhone
);
