namespace Waybill.Analysis.Tests;

public sealed class DependencyReaderTests
{
    private static readonly string Here = typeof(DependencyReaderTests).Assembly.Location;

    [Fact]
    public void Read_FixtureWithKnownDependencies_FindsEachPairOnce()
    {
        var found = Pairs(new FolderModules(new Dictionary<string, string>()));

        found
            .Should()
            .BeEquivalentTo([
                "ByBase > PriceBase",
                "ByInterface > IPriced",
                "ByGenericArgument > Price",
                "ByConstraint`1 > PriceBase",
                "ByAttribute > PricedByAttribute",
                "ByAttribute > Price",
                "ByCallInLambda > PriceList",
                "ByAsyncBody > PriceList",
            ]);
    }

    [Fact]
    public void Read_SharedTypeGivenToAModule_CountsItsDependencies()
    {
        var shared = new Dictionary<string, string> { ["SharedReader"] = "Billing" };

        Pairs(new FolderModules(shared)).Should().Contain("SharedReader > Price");
    }

    [Theory]
    [InlineData("Waybill.Pricing.Domain", "Pricing", false)]
    [InlineData("Waybill.Pricing.Contracts", "Pricing", true)]
    [InlineData("Waybill.SharedKernel", null, false)]
    [InlineData("Waybill.BuildingBlocks.Api", null, false)]
    public void ProjectModules_Assembly_GivesItsContext(
        string assembly,
        string? module,
        bool contracts
    )
    {
        var modules = new ProjectModules();

        modules.ModuleOf(assembly, "Any.Billing", "Any").Should().Be(module);
        modules.IsContracts(assembly).Should().Be(contracts);
    }

    private static IEnumerable<string> Pairs(ModuleMap modules) =>
        new DependencyReader(modules)
            .Read([Here])
            .Select(one => $"{Short(one.FromType)} > {Short(one.ToType)}");

    private static string Short(string type) => type[(type.LastIndexOf('.') + 1)..];
}
