using Waybill.SharedKernel;

namespace Waybill.Application.Delivery;

internal static class DeliveryJobs
{
    public static NotFound NotFound(ShipmentId shipmentId) =>
        new("Delivery job", shipmentId.ToString());
}
