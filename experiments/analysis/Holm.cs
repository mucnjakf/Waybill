namespace Waybill.Analysis;

/// <summary>Holm's correction for testing several hypotheses of one family.</summary>
public static class Holm
{
    /// <summary>The adjusted p-values, in the order given; one is significant if it is at most α.</summary>
    public static IReadOnlyList<double> Adjust(IReadOnlyList<double> pValues)
    {
        var adjusted = new double[pValues.Count];
        var largest = 0.0;
        foreach (var (rank, (index, p)) in pValues.Index().OrderBy(entry => entry.Item).Index())
        {
            largest = Math.Max(largest, Math.Min(1, (pValues.Count - rank) * p));
            adjusted[index] = largest;
        }

        return adjusted;
    }
}
