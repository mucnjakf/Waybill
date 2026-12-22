namespace Waybill.Harness;

/// <summary>The probes of a cut-over (preregistration §7.4): their rate, and how long they run before and after the script.</summary>
public static class CutOverTimes
{
    /// <summary>On the affected operations together.</summary>
    public const int ProbesPerSecond = 20;

    /// <summary>A probe unanswered for this long is given up; it has failed after 1 s already.</summary>
    public const int RequestTimeoutSeconds = 2;

    /// <summary>The first requests of a version just started are slow, so the probes of this time are not judged.</summary>
    public const int WarmupSeconds = 15;

    /// <summary>Then every probe must succeed, or it is not the cut-over that makes them fail.</summary>
    public const int BeforeSeconds = 15;

    /// <summary>The probes go on for this long after the script has ended, so that slow first requests of the new version count.</summary>
    public const int AfterSeconds = 40;

    /// <summary>At the end of <see cref="AfterSeconds"/> the new version must have answered every probe for this long.</summary>
    public const int RecoveredSeconds = 10;

    /// <summary>Far longer than any cut-over; the harness stops the probes when it is done.</summary>
    public const int MostSeconds = 1200;
}
