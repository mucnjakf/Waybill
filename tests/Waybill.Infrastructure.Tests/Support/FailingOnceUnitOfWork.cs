using Waybill.Billing.Application;
using Waybill.Billing.Infrastructure.Persistence;

namespace Waybill.Infrastructure.Tests.Support;

/// <summary>Billing's unit of work on a database that fails the first save.</summary>
internal sealed class FailingOnceUnitOfWork(BillingDbContext dbContext, FailOnce failOnce)
    : IBillingUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        failOnce.Attempt();
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
