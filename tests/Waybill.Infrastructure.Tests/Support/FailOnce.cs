namespace Waybill.Infrastructure.Tests.Support;

/// <summary>Lets the first attempt of an operation fail, across the scopes of its retries.</summary>
internal sealed class FailOnce
{
    private int _attempts;

    public int Failures { get; private set; }

    public void Attempt()
    {
        if (Interlocked.Increment(ref _attempts) == 1)
        {
            Failures++;
            throw new InvalidOperationException("The first attempt fails.");
        }
    }
}
