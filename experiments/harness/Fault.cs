namespace Waybill.Harness;

/// <summary>The fault scenarios (preregistration §5.3). Each runs the steady mix at L2 and injects its fault in the measured window.</summary>
public enum Fault
{
    /// <summary>Payment outage: the payment provider answers every request with an error.</summary>
    Fs1,

    /// <summary>Notification degradation: the notification provider adds 2 s of latency and fails half of the requests.</summary>
    Fs2,

    /// <summary>Crash: the process of the deployable hosting Tracking is killed, and the container runtime restarts it.</summary>
    Fs3,
}
