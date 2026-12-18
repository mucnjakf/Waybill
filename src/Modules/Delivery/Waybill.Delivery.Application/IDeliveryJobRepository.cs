using Waybill.Delivery.Domain;
using Waybill.SharedKernel;

namespace Waybill.Delivery.Application;

public interface IDeliveryJobRepository
{
    Task<DeliveryJob?> FindByShipmentAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    );

    void Add(DeliveryJob deliveryJob);
}
