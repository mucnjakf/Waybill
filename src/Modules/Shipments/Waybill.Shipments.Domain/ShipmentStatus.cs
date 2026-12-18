namespace Waybill.Shipments.Domain;

public enum ShipmentStatus
{
    Pending,
    Confirmed,
    Rejected,
    Cancelled,
    PickedUp,
    Delivered,
}
