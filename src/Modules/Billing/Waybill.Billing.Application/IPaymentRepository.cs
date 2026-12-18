using Waybill.Billing.Domain;
using Waybill.SharedKernel;

namespace Waybill.Billing.Application;

public interface IPaymentRepository
{
    Task<Payment?> FindByShipmentAsync(ShipmentId shipmentId, CancellationToken cancellationToken);

    void Add(Payment payment);
}
