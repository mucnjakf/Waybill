namespace Waybill.Harness;

/// <summary>An attempt that could not start because the stage or the plan does not allow it; repeating it would not help.</summary>
public sealed record TrialRefused;
