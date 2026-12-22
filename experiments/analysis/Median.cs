namespace Waybill.Analysis;

/// <summary>Medians and percentiles of trial values.</summary>
public static class Median
{
    /// <summary>The middle value, or the mean of the two middle values.</summary>
    public static double Of(IReadOnlyCollection<double> values) =>
        Percentile([.. values.Order()], 0.5);

    /// <summary>A percentile of values in ascending order, interpolated linearly between the two nearest ones.</summary>
    public static double Percentile(IReadOnlyList<double> ascending, double share)
    {
        ArgumentOutOfRangeException.ThrowIfZero(ascending.Count);
        var position = share * (ascending.Count - 1);
        var below = (int)Math.Floor(position);
        var above = Math.Min(below + 1, ascending.Count - 1);
        var between = position - below;
        // The first case also keeps an unbounded value, such as a booking that never finished, from giving no number at all.
        return between == 0 || ascending[below].Equals(ascending[above])
            ? ascending[below]
            : ascending[below] + (between * (ascending[above] - ascending[below]));
    }
}
