namespace Waybill.SharedKernel;

/// <summary>
/// An event a module publishes for other modules, through its contracts. It carries only shared
/// kernel types and primitives, so that consumers depend on nothing else of the publisher.
/// </summary>
public interface IIntegrationEvent
{
    /// <summary>
    /// The shipment the event concerns. The events of one shipment are handled in the order they
    /// were published.
    /// </summary>
    ShipmentId ShipmentId { get; }

    DateTimeOffset OccurredAt { get; }
}
