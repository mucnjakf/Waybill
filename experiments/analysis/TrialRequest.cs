namespace Waybill.Analysis;

/// <summary>One request of a trial's measured window, as k6 saw it.</summary>
/// <param name="EndedAt">When the answer arrived, in Unix milliseconds: k6 records a request when it ends.</param>
/// <param name="Milliseconds">How long the answer took.</param>
/// <param name="Operation">O1 to O11, as in the preregistration.</param>
/// <param name="Phase">The phase of the trial: measure, or a step of a ramp.</param>
/// <param name="Succeeded">Whether the answer was the expected one.</param>
public readonly record struct TrialRequest(
    long EndedAt,
    double Milliseconds,
    string Operation,
    string Phase,
    bool Succeeded
)
{
    public double StartedAt => EndedAt - Milliseconds;
}
