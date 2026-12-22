namespace Waybill.Analysis;

/// <summary>The ratio between the medians of two stages, with its 90 % confidence interval (preregistration §9.1).</summary>
public sealed record RatioInterval(double Ratio, double Lower, double Upper)
{
    private const int Resamples = 10_000;
    private const double Tail = 0.05;

    /// <summary>Percentile bootstrap: the trials of each stage are drawn again with replacement, independently of the other stage's.</summary>
    /// <param name="numerator">One value per trial of the stage above the line.</param>
    /// <param name="denominator">One value per trial of the stage below the line.</param>
    /// <param name="seed">The same seed gives the same interval.</param>
    public static RatioInterval Bootstrap(
        IReadOnlyList<double> numerator,
        IReadOnlyList<double> denominator,
        int seed
    )
    {
        var random = new Random(seed);
        var ratios = new double[Resamples];
        for (var resample = 0; resample < Resamples; resample++)
        {
            ratios[resample] =
                Median.Of(Draw(numerator, random)) / Median.Of(Draw(denominator, random));
        }

        Array.Sort(ratios);
        return new RatioInterval(
            Median.Of(numerator) / Median.Of(denominator),
            Median.Percentile(ratios, Tail),
            Median.Percentile(ratios, 1 - Tail)
        );
    }

    private static double[] Draw(IReadOnlyList<double> values, Random random) =>
        [.. values.Select(_ => values[random.Next(values.Count)])];
}
