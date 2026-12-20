using System.Globalization;
using Waybill.Domain.Delivery;

namespace Waybill.Domain.Tracking;

/// <summary>
/// The wording of each tracking event, shared by the application and by the generated data set so
/// that a seeded timeline reads like one the system recorded.
/// </summary>
public static class TrackingDescriptions
{
    public const string Booked = "The shipment was booked.";

    public const string Cancelled = "The shipment was cancelled.";

    public static string PickedUp(CourierId courier) =>
        $"The parcels were picked up by courier {courier}.";

    public static string DeliveryAttemptFailed(int attemptNumber, string reason) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"Delivery attempt {attemptNumber} failed: {reason}"
        );

    public static string Delivered(string receivedBy) =>
        $"The parcels were delivered and received by {receivedBy}.";

    public static string PlacedInLocker(string lockerId) =>
        $"The parcels are in locker {lockerId} and can be collected.";

    public static string CollectedFromLocker(string lockerId) =>
        $"The parcels were collected from locker {lockerId}.";
}
