using Waybill.SharedKernel;
using Waybill.Shipments.Domain;

namespace Waybill.DataGenerator.Rows;

public sealed record ShipmentRow(
    Guid Id,
    string TrackingNumber,
    ServiceLevel ServiceLevel,
    ShipmentStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset ConfirmedAt,
    DateTimeOffset? CancelledAt,
    DateTimeOffset? PickedUpAt,
    DateTimeOffset? DeliveredAt,
    Money Price,
    PartyRow Sender,
    PartyRow Recipient,
    IReadOnlyList<ParcelRow> Parcels
);
