using Waybill.Domain.Common;
using Waybill.Domain.Delivery;

namespace Waybill.Application.Delivery;

public interface IDeliveryJobRepository
{
    Task<DeliveryJob?> FindByShipmentAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    );

    void Add(DeliveryJob deliveryJob);
}
