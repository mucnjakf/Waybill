using Waybill.Shipments.Application;

namespace Waybill.Application.Tests.Fakes;

/// <summary>Records how many times Shipments saved its change.</summary>
internal sealed class FakeShipmentsUnitOfWork : IShipmentsUnitOfWork
{
    public int Saves { get; private set; }

    /// <summary>When set, the next save throws it, as a database that fails at the commit would.</summary>
    public Exception? NextSaveFailure { get; set; }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (NextSaveFailure is { } failure)
        {
            NextSaveFailure = null;
            return Task.FromException(failure);
        }

        Saves++;
        return Task.CompletedTask;
    }

    /// <summary>Forgets what was saved so far, so a test counts only what happens after.</summary>
    public void Forget() => Saves = 0;
}
