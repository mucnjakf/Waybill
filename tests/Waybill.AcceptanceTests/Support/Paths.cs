using System.Globalization;

namespace Waybill.AcceptanceTests.Support;

/// <summary>The public endpoints, O1 to O11 of the preregistration.</summary>
public static class Paths
{
    public const string Shipments = "/api/shipments";

    public const string Quotes = "/api/pricing/quotes";

    public const string Tariffs = "/api/pricing/tariffs";

    public static string Timeline(string trackingNumber) => $"/api/tracking/{trackingNumber}";

    public static string Shipment(Guid id) => $"{Shipments}/{id}";

    public static string Cancel(Guid id) => $"{Shipments}/{id}/cancel";

    public static string Payment(Guid shipmentId) => $"/api/billing/payments/{shipmentId}";

    public static string PickupSlots(string postalCode, DateOnly date) =>
        string.Create(
            CultureInfo.InvariantCulture,
            $"/api/delivery/pickup-slots?postalCode={postalCode}&date={date:yyyy-MM-dd}"
        );

    public static string Pickup(Guid shipmentId) => $"/api/delivery/shipments/{shipmentId}/pickup";

    public static string Attempts(Guid shipmentId) =>
        $"/api/delivery/shipments/{shipmentId}/attempts";

    public static string Collection(Guid shipmentId) =>
        $"/api/delivery/shipments/{shipmentId}/collection";

    public static string Notifications(Guid shipmentId) =>
        $"/api/notifications?shipmentId={shipmentId}";
}
