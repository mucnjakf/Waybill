using Microsoft.EntityFrameworkCore;
using Waybill.Billing.Application;
using Waybill.Billing.Domain;
using Waybill.SharedKernel;

namespace Waybill.Billing.Infrastructure.Persistence;

internal sealed class PaymentRepository(BillingDbContext dbContext) : IPaymentRepository
{
    public Task<Payment?> FindByShipmentAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    ) =>
        dbContext.Payments.SingleOrDefaultAsync(p => p.ShipmentId == shipmentId, cancellationToken);

    public void Add(Payment payment) => dbContext.Payments.Add(payment);
}
