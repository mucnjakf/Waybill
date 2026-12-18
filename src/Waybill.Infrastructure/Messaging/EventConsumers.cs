using Waybill.Application.Billing;
using Waybill.Application.Notifications;
using Waybill.Application.Shipments;
using Waybill.BuildingBlocks.Infrastructure.Messaging;

namespace Waybill.Infrastructure.Messaging;

/// <summary>
/// The contexts not yet extracted that consume integration events, one queue each. A test checks that
/// every event handler of the application and of the modules is a consumer exactly once.
/// </summary>
internal static class EventConsumers
{
    public static IReadOnlyList<EventConsumer> All { get; } =
    [
        new("shipments", typeof(ShipmentProgress)),
        new("billing", typeof(PaymentSettlement)),
        new("notifications", typeof(NotificationSender)),
    ];
}
