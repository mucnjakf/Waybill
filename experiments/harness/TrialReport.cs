namespace Waybill.Harness;

/// <summary>Everything printed after a trial, for the person running it, and the reasons that exclude it (preregistration §6.4).</summary>
public static class TrialReport
{
    /// <summary>Prints the reports and returns why the trial is excluded, if it is.</summary>
    public static IReadOnlyList<string> Print(Stage stage, string results)
    {
        string?[] exclusions = [LoadReport.Print(results), ResourceReport.Print(stage, results)];
        BookingReport.Print(results);
        FaultReport.Print(results);
        return [.. exclusions.OfType<string>()];
    }
}
