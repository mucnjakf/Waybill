namespace Waybill.Harness;

/// <summary>
/// The search for L_max (preregistration §5.4): the highest constant rate at which S0 meets the SLO in three consecutive runs, in
/// steps of 5 % of the first estimate. A step passes after three runs in a row that meet the SLO, and fails at the first that does not.
/// From the estimate the search goes up while the steps pass, or down until one does. It depends only on the runs so far, so a
/// calibration continues after an interruption from its log.
/// </summary>
public static class CalibrationSearch
{
    public const double StepShare = 0.05;

    public const int RunsToPass = 3;

    /// <summary>The lowest step: 5 % of the estimate.</summary>
    public const int LowestStep = -19;

    public static double RateOf(double estimate, int step) =>
        Math.Round(estimate * (1 + (StepShare * step)), 2);

    public static CalibrationNext Next(IReadOnlyList<CalibrationRun> runs)
    {
        bool? Passed(int step)
        {
            var atStep = runs.Where(run => run.Step == step).ToList();
            return atStep.Any(run => !run.Meets) ? false
                : atStep.Count >= RunsToPass ? true
                : null;
        }

        var first = Passed(0);
        if (first is null)
        {
            return new RunAtStep(0);
        }

        if (first.Value)
        {
            for (var step = 1; ; step++)
            {
                var passed = Passed(step);
                if (passed is null)
                {
                    return new RunAtStep(step);
                }

                if (!passed.Value)
                {
                    return new LMaxFound(step - 1);
                }
            }
        }

        for (var step = -1; step >= LowestStep; step--)
        {
            var passed = Passed(step);
            if (passed is null)
            {
                return new RunAtStep(step);
            }

            if (passed.Value)
            {
                return new LMaxFound(step);
            }
        }

        return new LMaxNotFound();
    }
}
