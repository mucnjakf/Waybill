namespace Waybill.Analysis.Tests;

public sealed class ChangeReachTests
{
    private static readonly string Here = typeof(ChangeReachTests).Assembly.Location;

    private static readonly FolderModules Folders = new(new Dictionary<string, string>());

    [Fact]
    public void Read_ModulesInOneAssembly_LeaveEveryTypeOpen()
    {
        var types = new ModuleTypeReader(Folders, NoReferences()).Read([Here]);

        types.Should().Contain(new ModuleType("Pricing", "Fixture.Pricing.Price", Open: true));
        types.Should().OnlyContain(type => type.Open);
        types.Should().NotContain(type => type.Name.Contains("Migration"));
        types.Should().NotContain(type => type.Name.Contains('<'));
    }

    [Fact]
    public void Of_FixtureWithKnownDependencies_CountsTypesAndModules()
    {
        ModuleType[] types =
        [
            new("Pricing", "Price", Open: true),
            new("Pricing", "Band", Open: false),
            new("Billing", "Payment", Open: true),
            new("Billing", "Refund", Open: true),
        ];
        TypeDependency[] dependencies =
        [
            new("Billing", "Payment", "Pricing", "Price", ThroughContracts: true),
            new("Billing", "Refund", "Pricing", "Price", ThroughContracts: true),
            new("Shipments", "Shipment", "Pricing", "Price", ThroughContracts: true),
        ];

        var reach = ChangeReach.Of(types, dependencies);

        reach.Should().Be(new ChangeReach(Types: 4, Open: 3, Used: 1, MeanModules: 0.5));
        reach.OpenShare.Should().Be(0.75);
        reach.UsedShare.Should().Be(0.25);
    }

    [Fact]
    public void CanUse_ReferenceThroughAnotherProject_IsFollowedOneWay()
    {
        var references = new ProjectReferences(
            new Dictionary<string, IReadOnlyList<string>>
            {
                ["Shipments.Infrastructure"] = ["Shipments.Application"],
                ["Shipments.Application"] = ["Pricing.Contracts"],
            }
        );

        references.CanUse("Shipments.Infrastructure", "Pricing.Contracts").Should().BeTrue();
        references.CanUse("Pricing.Contracts", "Shipments.Application").Should().BeFalse();
        references.CanUse("Shipments.Application", "Pricing.Domain").Should().BeFalse();
    }

    private static ProjectReferences NoReferences() =>
        new(new Dictionary<string, IReadOnlyList<string>>());
}
