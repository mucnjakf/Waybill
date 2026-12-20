namespace Waybill.Domain.Tracking;

public enum TrackingEventType
{
    Booked,
    PickedUp,
    DeliveryAttemptFailed,
    Delivered,
    Cancelled,
    PlacedInLocker,
    CollectedFromLocker,
}
