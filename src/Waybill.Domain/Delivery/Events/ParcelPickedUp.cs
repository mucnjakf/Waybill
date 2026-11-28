using Waybill.Domain.Common;

namespace Waybill.Domain.Delivery.Events;

public sealed record ParcelPickedUp(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    CourierId Courier,
    DateTimeOffset OccurredAt
) : IDomainEvent;
