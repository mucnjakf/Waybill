namespace Waybill.Analysis;

/// <summary>Whether one stage's trial values are greater than another's (preregistration §9.1).</summary>
/// <param name="P">The one-sided p-value of the Mann–Whitney U test, before the Holm correction.</param>
/// <param name="A12">Vargha and Delaney's effect size: the chance that a trial of the first stage beats one of the second, ties counting half.</param>
public sealed record Superiority(double P, double A12)
{
    /// <summary>From here on the effect counts as large.</summary>
    public const double LargeEffect = 0.71;

    /// <summary>The level of significance.</summary>
    public const double Alpha = 0.05;

    /// <summary>Tests whether <paramref name="first"/> tends to be greater than <paramref name="second"/>.</summary>
    /// <remarks>
    /// The p-value is exact: the share of all ways to divide the pooled values between the stages that give a U at
    /// least as large. Unlike the usual tables and the normal approximation, this also holds with ties and few trials.
    /// </remarks>
    public static Superiority Of(IReadOnlyList<double> first, IReadOnlyList<double> second)
    {
        ArgumentOutOfRangeException.ThrowIfZero(first.Count);
        ArgumentOutOfRangeException.ThrowIfZero(second.Count);
        var twiceU = first.Sum(one => second.Sum(other => 1 + one.CompareTo(other)));
        return new Superiority(
            ShareAtLeast(DoubledRanks(first, second), first.Count, twiceU),
            twiceU / (2.0 * first.Count * second.Count)
        );
    }

    /// <summary>Twice the rank of every pooled value; doubled, the mean rank of tied values is a whole number.</summary>
    private static int[] DoubledRanks(IReadOnlyList<double> first, IReadOnlyList<double> second)
    {
        double[] pooled = [.. first, .. second];
        return [.. pooled.Select(one => 1 + pooled.Sum(other => 1 + one.CompareTo(other)))];
    }

    private static double ShareAtLeast(int[] doubledRanks, int chosen, int twiceU)
    {
        // ways[n][s]: in how many ways n of the values have doubled ranks that add up to s.
        var ways = new double[chosen + 1][];
        for (var count = 0; count <= chosen; count++)
        {
            ways[count] = new double[doubledRanks.Sum() + 1];
        }

        ways[0][0] = 1;
        foreach (var rank in doubledRanks)
        {
            for (var count = chosen; count > 0; count--)
            {
                for (var sum = ways[count].Length - 1; sum >= rank; sum--)
                {
                    ways[count][sum] += ways[count - 1][sum - rank];
                }
            }
        }

        // U is the sum of the ranks minus the smallest sum possible, n(n + 1) / 2.
        var least = twiceU + (chosen * (chosen + 1));
        return ways[chosen].Skip(least).Sum() / ways[chosen].Sum();
    }
}
