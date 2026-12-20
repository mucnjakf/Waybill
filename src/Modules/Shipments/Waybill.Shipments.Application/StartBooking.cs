using Waybill.Delivery.Contracts;
using Waybill.SharedKernel;

namespace Waybill.Shipments.Application;

/// <summary>Starts the <see cref="BookingSaga"/> of a shipment that was saved as pending.</summary>
public sealed record StartBooking(
    ShipmentId ShipmentId,
    TrackingNumber TrackingNumber,
    PickupSlotId PickupSlotId,
    Money Price,
    PostalCode? DeliveryPostalCode = null
);
