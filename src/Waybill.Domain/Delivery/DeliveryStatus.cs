namespace Waybill.Domain.Delivery;

public enum DeliveryStatus
{
    AwaitingPickup,
    PickedUp,
    Delivered,
    Failed,
    Cancelled,
    InLocker,
}
