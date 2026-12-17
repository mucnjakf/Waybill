using Waybill.Domain.Delivery;

namespace Waybill.DataGenerator.Rows;

public sealed record DeliveryJobRow(
    Guid Id,
    Guid ShipmentId,
    string TrackingNumber,
    int Area,
    Guid PickupSlotId,
    string AssignedCourier,
    DateTimeOffset CreatedAt,
    DeliveryStatus Status,
    string? PickedUpBy,
    DateTimeOffset? PickedUpAt,
    DateTimeOffset? DeliveredAt,
    IReadOnlyList<AttemptRow> Attempts
);
