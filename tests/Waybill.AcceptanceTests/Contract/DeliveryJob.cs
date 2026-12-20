namespace Waybill.AcceptanceTests.Contract;

public sealed record DeliveryJob(
    Guid Id,
    Guid ShipmentId,
    string TrackingNumber,
    DeliveryStatus Status,
    Guid PickupSlotId,
    int DeliveryArea,
    string AssignedCourier,
    string? PickedUpBy,
    DateTimeOffset? PickedUpAt,
    DateTimeOffset? DeliveredAt,
    IReadOnlyList<DeliveryAttempt> Attempts
);
