using Waybill.Application.Shipments;
using Waybill.BuildingBlocks.Infrastructure.Messaging;

namespace Waybill.Infrastructure.Messaging;

/// <summary>
/// The consumers of integration events in Shipments, the context not yet extracted, one queue each.
/// A test checks that every event handler of the application and of the modules is a consumer
/// exactly once.
/// </summary>
internal static class EventConsumers
{
    public static IReadOnlyList<EventConsumer> All { get; } =
    [new("shipments", typeof(ShipmentProgress))];
}
