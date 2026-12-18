using Waybill.SharedKernel;

namespace Waybill.Delivery.Domain.Events;

public sealed record ParcelDelivered(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    string ReceivedBy,
    DateTimeOffset OccurredAt
) : IDomainEvent;
