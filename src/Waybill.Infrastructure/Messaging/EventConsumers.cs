using Waybill.Application.Billing;
using Waybill.Application.Notifications;
using Waybill.Application.Shipments;
using Waybill.Application.Tracking;

namespace Waybill.Infrastructure.Messaging;

/// <summary>
/// The contexts that consume domain events, one queue each. A test checks that every event handler of
/// the application is listed here exactly once.
/// </summary>
internal static class EventConsumers
{
    public static IReadOnlyList<EventConsumer> All { get; } =
    [
        new("shipments", typeof(ShipmentProgress)),
        new("billing", typeof(PaymentSettlement)),
        new("tracking", typeof(TrackingTimelineUpdater)),
        new("notifications", typeof(NotificationSender)),
    ];
}
