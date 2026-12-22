namespace Waybill.Analysis;

/// <summary>
/// How far a change to a type can spread to other modules. Added after H2 was known; decides no hypothesis.
/// </summary>
/// <param name="Types">The types of all modules.</param>
/// <param name="Open">Those that code of another module could use.</param>
/// <param name="Used">Those that code of another module uses.</param>
/// <param name="MeanModules">How many other modules use a type, on average over all types.</param>
public sealed record ChangeReach(int Types, int Open, int Used, double MeanModules)
{
    public double OpenShare => (double)Open / Types;

    public double UsedShare => (double)Used / Types;

    public static ChangeReach Of(
        IReadOnlyCollection<ModuleType> types,
        IEnumerable<TypeDependency> dependencies
    )
    {
        var users = dependencies
            .GroupBy(one => one.ToType)
            .ToDictionary(
                type => type.Key,
                type => type.Select(one => one.FromModule).Distinct().Count()
            );
        return new ChangeReach(
            types.Count,
            types.Count(type => type.Open),
            types.Count(type => users.ContainsKey(type.Name)),
            types.Average(type => users.GetValueOrDefault(type.Name))
        );
    }
}
