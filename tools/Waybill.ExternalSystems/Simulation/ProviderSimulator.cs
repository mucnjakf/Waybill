namespace Waybill.ExternalSystems.Simulation;

/// <summary>
/// Simulates one provider's latency and failures. Failures are deterministic rather than random: the
/// n-th request fails exactly when ⌊n·rate⌋ steps up, so a rate of 0.5 alternates between failing and
/// succeeding, and every run with the same requests fails the same ones.
/// </summary>
public sealed class ProviderSimulator(string name, ProviderBehaviour configured)
{
    private readonly ProviderBehaviour _configured = configured;

    private ProviderBehaviour _current = configured;

    private long _requests;

    public string Name => name;

    public ProviderBehaviour Current => Volatile.Read(ref _current);

    /// <summary>Changes the behaviour at run time, for fault injection.</summary>
    public void Change(ProviderBehaviour behaviour) => Volatile.Write(ref _current, behaviour);

    /// <summary>Returns to the configured behaviour.</summary>
    public void Reset() => Change(_configured);

    /// <summary>Waits for the latency, then decides whether this request fails.</summary>
    public async Task<bool> ShouldFailAsync(CancellationToken cancellationToken)
    {
        var behaviour = Current;
        if (behaviour.LatencyMs > 0)
        {
            await Task.Delay(behaviour.LatencyMs, cancellationToken);
        }

        return Fails(Interlocked.Increment(ref _requests), behaviour.FailureRate);
    }

    internal static bool Fails(long request, decimal failureRate) =>
        decimal.Floor(request * failureRate) > decimal.Floor((request - 1) * failureRate);
}
