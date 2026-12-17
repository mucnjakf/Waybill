using Microsoft.EntityFrameworkCore;
using Waybill.Application.Billing;
using Waybill.Domain.Billing;
using Waybill.Domain.Common;

namespace Waybill.Infrastructure.Persistence.Repositories;

internal sealed class PaymentRepository(WaybillDbContext dbContext) : IPaymentRepository
{
    public Task<Payment?> FindByShipmentAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    ) =>
        dbContext.Payments.SingleOrDefaultAsync(p => p.ShipmentId == shipmentId, cancellationToken);

    public void Add(Payment payment) => dbContext.Payments.Add(payment);
}
