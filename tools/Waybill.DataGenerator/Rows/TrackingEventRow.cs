using Waybill.Domain.Tracking;

namespace Waybill.DataGenerator.Rows;

public sealed record TrackingEventRow(
    Guid Id,
    string TrackingNumber,
    Guid ShipmentId,
    TrackingEventType Type,
    string Description,
    DateTimeOffset OccurredAt
);
