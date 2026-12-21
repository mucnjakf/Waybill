namespace Waybill.Harness;

/// <summary>
/// When a trial's fault happens: in the middle third of the measured window, so that the window has as long before the fault as
/// after it. With the protocol's 180 s, the fault starts 60 s into the window and FS1 and FS2 last 60 s, as §5.3 registers them.
/// </summary>
public sealed record FaultPlan
{
    public required Fault Fault { get; init; }

    /// <summary>From the start of the trial, warm-up included.</summary>
    public required int StartSeconds { get; init; }

    /// <summary>How long FS1 and FS2 last. FS3 has no length: the runtime restarts the process as soon as it can.</summary>
    public required int Seconds { get; init; }

    public static FaultPlan In(Fault fault, LoadPhase measured) =>
        new()
        {
            Fault = fault,
            StartSeconds = measured.StartSeconds + (measured.Seconds / 3),
            Seconds = measured.Seconds / 3,
        };
}
