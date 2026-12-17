namespace Waybill.Domain.Common;

/// <summary>Something that happened in the domain that other parts of the system may react to.</summary>
public interface IDomainEvent
{
    /// <summary>
    /// The shipment the event concerns. Every event in this domain concerns exactly one shipment, and
    /// the events of one shipment are handled in the order they were raised.
    /// </summary>
    ShipmentId ShipmentId { get; }

    DateTimeOffset OccurredAt { get; }
}
