using Waybill.Application.Common.Events;

namespace Waybill.Delivery.Contracts;

/// <summary>
/// A courier picked up the parcels of a shipment. The courier is named by its identifier, for
/// example <c>C07-2</c>.
/// </summary>
public sealed record ParcelPickedUp(
    Guid ShipmentId,
    string TrackingNumber,
    string Courier,
    DateTimeOffset OccurredAt
) : IIntegrationEvent;
