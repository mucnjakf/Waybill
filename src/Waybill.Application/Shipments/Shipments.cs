using Waybill.Application.Common;
using Waybill.Domain.Common;

namespace Waybill.Application.Shipments;

internal static class Shipments
{
    public static NotFound NotFound(ShipmentId shipmentId) =>
        new("Shipment", shipmentId.ToString());
}
