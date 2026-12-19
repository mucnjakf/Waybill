namespace Waybill.Application.Common.Events;

/// <summary>
/// An event the monolith publishes for the Notifications service. It carries plain values only, so
/// that the two applications share nothing but the message.
/// </summary>
public interface IIntegrationEvent
{
    /// <summary>
    /// The shipment the event concerns. The events of one shipment are handled in the order they
    /// were published.
    /// </summary>
    Guid ShipmentId { get; }

    DateTimeOffset OccurredAt { get; }
}
