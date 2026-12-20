namespace Waybill.Tracking.Domain;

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
