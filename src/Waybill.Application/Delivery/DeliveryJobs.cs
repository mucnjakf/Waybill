using Waybill.Application.Common;
using Waybill.Domain.Common;

namespace Waybill.Application.Delivery;

internal static class DeliveryJobs
{
    public static NotFound NotFound(ShipmentId shipmentId) =>
        new("Delivery job", shipmentId.ToString());
}
