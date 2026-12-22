namespace Waybill.Analysis;

/// <summary>The four measures of a stage that make up the maintainability composite (preregistration §9.3); lower is better.</summary>
/// <remarks>The last three are means over the features F1 to F3.</remarks>
public sealed record Maintainability(
    double Dependencies,
    double Churn,
    double Files,
    double Modules
)
{
    /// <summary>H2: at most this many times the microservices' composite.</summary>
    public const double MostOfS2 = 1.15;

    /// <summary>H2: at most this share of the monolith's composite.</summary>
    public const double MostOfS0 = 0.75;

    /// <summary>C: the geometric mean of the four ratios to S0, so that C of S0 is 1.</summary>
    public double CompositeAgainst(Maintainability s0) =>
        Math.Pow(
            Dependencies
                / s0.Dependencies
                * (Churn / s0.Churn)
                * (Files / s0.Files)
                * (Modules / s0.Modules),
            1.0 / 4
        );

    /// <summary>H2 (preregistration §9.2): both of its conditions, from the composites, where S0's is 1.</summary>
    public static bool SupportsH2(double s1, double s2) => s1 <= MostOfS2 * s2 && s1 <= MostOfS0;
}
