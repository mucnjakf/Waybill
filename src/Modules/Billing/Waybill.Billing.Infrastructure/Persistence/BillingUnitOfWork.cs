using Waybill.Billing.Application;

namespace Waybill.Billing.Infrastructure.Persistence;

internal sealed class BillingUnitOfWork(BillingDbContext dbContext) : IBillingUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
