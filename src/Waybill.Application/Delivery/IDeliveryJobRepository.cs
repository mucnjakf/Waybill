using Waybill.Domain.Delivery;
using Waybill.SharedKernel;

namespace Waybill.Application.Delivery;

public interface IDeliveryJobRepository
{
    Task<DeliveryJob?> FindByShipmentAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    );

    void Add(DeliveryJob deliveryJob);
}
