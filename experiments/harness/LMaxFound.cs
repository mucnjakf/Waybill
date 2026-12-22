namespace Waybill.Harness;

/// <summary>The calibration is done: S0 met the SLO three times in a row at this step, and not at the one above.</summary>
public sealed record LMaxFound(int Step);
