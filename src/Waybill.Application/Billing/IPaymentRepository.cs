using Waybill.Domain.Billing;
using Waybill.Domain.Common;

namespace Waybill.Application.Billing;

public interface IPaymentRepository
{
    Task<Payment?> FindByShipmentAsync(ShipmentId shipmentId, CancellationToken cancellationToken);

    void Add(Payment payment);
}
