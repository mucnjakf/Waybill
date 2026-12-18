using Waybill.SharedKernel;

namespace Waybill.Delivery.Domain.Events;

public sealed record ParcelPickedUp(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    CourierId Courier,
    DateTimeOffset OccurredAt
) : IDomainEvent;
