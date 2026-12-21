namespace Waybill.Harness;

/// <summary>How long each phase of a trial lasts, in seconds. Shorter times are only for trying the harness out.</summary>
public sealed record LoadTimes(int Warmup, int Measure, int Step)
{
    /// <summary>The run protocol: 60 s of warm-up, 180 s measured, ramp steps of 60 s (preregistration §5.3, §6.3).</summary>
    public static LoadTimes Protocol { get; } = new(60, 180, 60);

    public bool IsProtocol => this == Protocol;
}
