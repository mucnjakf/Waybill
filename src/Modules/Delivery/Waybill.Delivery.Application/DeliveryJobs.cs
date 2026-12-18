using Waybill.SharedKernel;

namespace Waybill.Delivery.Application;

internal static class DeliveryJobs
{
    public static NotFound NotFound(ShipmentId shipmentId) =>
        new("Delivery job", shipmentId.ToString());
}
