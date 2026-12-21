namespace Waybill.Harness;

/// <summary>An attempt in which the harness failed rather than the system under test; the trial is repeated (preregistration §6.4).</summary>
public sealed record TrialExcluded(IReadOnlyList<string> Reasons);
