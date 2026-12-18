using Waybill.SharedKernel;

namespace Waybill.Shipments.Application;

internal static class Shipments
{
    public static NotFound NotFound(ShipmentId shipmentId) =>
        new("Shipment", shipmentId.ToString());
}
