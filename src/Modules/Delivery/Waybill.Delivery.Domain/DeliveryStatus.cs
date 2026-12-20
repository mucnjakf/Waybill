namespace Waybill.Delivery.Domain;

public enum DeliveryStatus
{
    AwaitingPickup,
    PickedUp,
    Delivered,
    Failed,
    Cancelled,
    InLocker,
}
