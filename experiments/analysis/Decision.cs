using System.Globalization;

namespace Waybill.Analysis;

/// <summary>The outcome of one part of a decision rule (preregistration §9.2).</summary>
/// <param name="Part">Its name there, such as "H1 (a)".</param>
/// <param name="Measure">What was compared.</param>
/// <param name="Evidence">The figures the rule was applied to.</param>
/// <param name="Holds">Whether the rule is met.</param>
public sealed record Decision(string Part, string Measure, string Evidence, bool Holds)
{
    public static Decision OnRatio(
        string part,
        string measure,
        RatioInterval interval,
        Func<RatioInterval, bool> rule
    ) =>
        new(
            part,
            measure,
            string.Create(
                CultureInfo.InvariantCulture,
                $"ratio {interval.Ratio:0.000}; 90 % CI {interval.Lower:0.000} to {interval.Upper:0.000}"
            ),
            rule(interval)
        );

    public static Decision OnSuperiority(
        string part,
        string measure,
        Superiority superiority,
        double adjustedP
    ) =>
        new(
            part,
            measure,
            string.Create(
                CultureInfo.InvariantCulture,
                $"adjusted p {adjustedP:0.0000}; A12 {superiority.A12:0.000}"
            ),
            adjustedP <= Superiority.Alpha && superiority.A12 >= Superiority.LargeEffect
        );
}
