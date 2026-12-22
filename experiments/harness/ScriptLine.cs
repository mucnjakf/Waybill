namespace Waybill.Harness;

/// <summary>A line the cut-over script printed, with the seconds since the script started.</summary>
public sealed record ScriptLine(double At, string Text);
