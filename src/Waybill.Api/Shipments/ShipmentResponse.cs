using Waybill.Api.Common;
using Waybill.Domain.Common;
using Waybill.Domain.Shipments;

namespace Waybill.Api.Shipments;

public sealed record ShipmentResponse(
    Guid Id,
    string TrackingNumber,
    ShipmentStatus Status,
    string? RejectionReason,
    PartyDto Sender,
    PartyDto Recipient,
    IReadOnlyList<ParcelDto> Parcels,
    ServiceLevel ServiceLevel,
    MoneyDto Price,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ConfirmedAt,
    DateTimeOffset? RejectedAt,
    DateTimeOffset? CancelledAt,
    DateTimeOffset? PickedUpAt,
    DateTimeOffset? DeliveredAt,
    string? LockerId
)
{
    public static ShipmentResponse From(Shipment shipment) =>
        new(
            shipment.Id.Value,
            shipment.TrackingNumber.Value,
            shipment.Status,
            shipment.RejectionReason,
            PartyDto.From(shipment.Sender),
            PartyDto.From(shipment.Recipient),
            [.. shipment.Parcels.Select(ParcelDto.From)],
            shipment.ServiceLevel,
            MoneyDto.From(shipment.Price),
            shipment.CreatedAt,
            shipment.ConfirmedAt,
            shipment.RejectedAt,
            shipment.CancelledAt,
            shipment.PickedUpAt,
            shipment.DeliveredAt,
            shipment.LockerId?.Value
        );
}
