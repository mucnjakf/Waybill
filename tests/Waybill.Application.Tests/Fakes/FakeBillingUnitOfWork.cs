using Waybill.Billing.Application;

namespace Waybill.Application.Tests.Fakes;

/// <summary>Records how many times Billing saved.</summary>
internal sealed class FakeBillingUnitOfWork : IBillingUnitOfWork
{
    public int Saves { get; private set; }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        Saves++;
        return Task.CompletedTask;
    }

    public void Forget() => Saves = 0;
}
