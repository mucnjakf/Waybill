namespace Waybill.AcceptanceTests.Contract;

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
