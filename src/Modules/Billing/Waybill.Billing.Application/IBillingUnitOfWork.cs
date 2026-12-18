namespace Waybill.Billing.Application;

/// <summary>Saves what Billing's repository holds, in one transaction.</summary>
public interface IBillingUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
