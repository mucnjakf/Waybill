namespace Waybill.Analysis;

/// <summary>How much each attribute counts for one kind of organisation (preregistration §9.4).</summary>
public sealed record WeightProfile(string Name, IReadOnlyDictionary<Quality, double> Weights)
{
    /// <summary>How far each weight is varied in the sensitivity analysis.</summary>
    private const double Variation = 0.20;

    /// <summary>The three registered profiles.</summary>
    public static IReadOnlyList<WeightProfile> Registered { get; } =
    [
        Of("W1: small team, steady load", 0.15, 0.30, 0.05, 0.05, 0.20, 0.25),
        Of("W2: growing product, uneven load", 0.15, 0.10, 0.25, 0.20, 0.20, 0.10),
        Of("W3: high availability, high load", 0.15, 0.05, 0.30, 0.30, 0.15, 0.05),
    ];

    /// <summary>The profile with one weight at a time 20 % higher or lower, and all of them scaled to add up to 1 again.</summary>
    public IEnumerable<WeightProfile> Varied() =>
        from attribute in Weights.Keys
        from factor in (double[])[1 - Variation, 1 + Variation]
        let changed = Weights.ToDictionary(
            weight => weight.Key,
            weight => weight.Key == attribute ? weight.Value * factor : weight.Value
        )
        let sum = changed.Values.Sum()
        select new WeightProfile(
            $"{Name}, {attribute} x {factor}",
            changed.ToDictionary(weight => weight.Key, weight => weight.Value / sum)
        );

    private static WeightProfile Of(
        string name,
        double performance,
        double cost,
        double scalability,
        double resilience,
        double maintainability,
        double operationalComplexity
    ) =>
        new(
            name,
            new Dictionary<Quality, double>
            {
                [Quality.Performance] = performance,
                [Quality.Cost] = cost,
                [Quality.Scalability] = scalability,
                [Quality.Resilience] = resilience,
                [Quality.Maintainability] = maintainability,
                [Quality.OperationalComplexity] = operationalComplexity,
            }
        );
}
