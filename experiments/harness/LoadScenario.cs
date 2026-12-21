namespace Waybill.Harness;

/// <summary>How the arrival rate runs (preregistration §5.3). The fault scenarios run <see cref="Steady"/> at L2.</summary>
public enum LoadScenario
{
    /// <summary>The steady mix at a constant rate.</summary>
    Steady,

    /// <summary>The steady mix in ten steps from 0.5 to 2.0 × L_max.</summary>
    Capacity,

    /// <summary>The tracking-heavy mix in the capacity ramp.</summary>
    Scalability,
}
