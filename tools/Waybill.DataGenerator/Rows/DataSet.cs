namespace Waybill.DataGenerator.Rows;

/// <summary>Every generated row, table by table, in the order they are loaded.</summary>
public sealed record DataSet(
    IReadOnlyList<PickupSlotRow> PickupSlots,
    IReadOnlyList<ShipmentRow> Shipments,
    IReadOnlyList<PaymentRow> Payments,
    IReadOnlyList<DeliveryJobRow> DeliveryJobs,
    IReadOnlyList<TrackingEventRow> TrackingEvents,
    IReadOnlyList<NotificationRow> Notifications
);
