namespace Waybill.AcceptanceTests.Contract;

public sealed record Shipment(
    Guid Id,
    string TrackingNumber,
    ShipmentStatus Status,
    string? RejectionReason,
    Party Sender,
    Party Recipient,
    IReadOnlyList<Parcel> Parcels,
    ServiceLevel ServiceLevel,
    Money Price,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ConfirmedAt,
    DateTimeOffset? RejectedAt,
    DateTimeOffset? CancelledAt,
    DateTimeOffset? PickedUpAt,
    DateTimeOffset? DeliveredAt,
    string? LockerId
);
