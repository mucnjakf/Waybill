using System.Globalization;
using Waybill.Harness;

namespace Waybill.Analysis;

/// <summary>
/// The measures that need no running system (preregistration §9.3): the dependencies between modules in the final tags, the size of
/// the features F1 to F3 in every stage, and from both the maintainability composite with the decision on H2.
/// </summary>
public static class StaticMetrics
{
    private static readonly string[] Features = ["F1", "F2", "F3"];

    public static async Task RunAsync(string folder)
    {
        Directory.CreateDirectory(folder);
        Dictionary<string, IReadOnlyList<TypeDependency>> dependencies = [];
        IReadOnlyList<TypeDependency> withShared = [];
        List<(string Count, string Stage, ChangeReach Reach)> reach = [];
        await using (var s1 = await StageAssemblies.OfAsync(Stage.S1))
        {
            dependencies["S1"] = new DependencyReader(new ProjectModules()).Read(s1.Files);
            AddReach("main", "S1", s1, new ProjectModules(), dependencies["S1"]);
            await using var s0 = await StageAssemblies.OfAsync(Stage.S0);
            var folders = new FolderModules(new Dictionary<string, string>());
            dependencies["S0"] = new DependencyReader(folders).Read(s0.Files);
            AddReach("main", "S0", s0, folders, dependencies["S0"]);
            // The types S0 keeps in common folders, given to the module in which S1 has a type of the same name.
            var shared = new FolderModules(TypeNames.ModulesOf(s1.Files, new ProjectModules()));
            withShared = new DependencyReader(shared).Read(s0.Files);
            AddReach("sensitivity: S0's common folders", "S0", s0, shared, withShared);
        }

        await using (var s2 = await StageAssemblies.OfAsync(Stage.S2))
        {
            dependencies["S2"] = new DependencyReader(new ProjectModules()).Read(s2.Files);
            AddReach("main", "S2", s2, new ProjectModules(), dependencies["S2"]);
        }

        await WriteDependenciesAsync(Path.Combine(folder, "dependencies.csv"), dependencies);
        await WriteReachAsync(Path.Combine(folder, "reach.csv"), reach);
        Dictionary<string, List<ChangeSize>> features = [];
        List<string> rows =
        [
            "feature,stage,churn,acceptance_test_churn,files,modules,module_names",
        ];
        foreach (var stage in Stage.All)
        {
            var name = stage.Id.ToUpperInvariant();
            features[name] = [];
            foreach (var feature in Features)
            {
                var size = await ChangeSize.BetweenAsync(stage.Tag, $"exp/{feature}-{name}");
                features[name].Add(size);
                rows.Add(
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"{feature},{name},{size.Churn},{size.AcceptanceTestChurn},{size.Files},{size.Modules.Count},{string.Join(' ', size.Modules)}"
                    )
                );
            }
        }

        await File.WriteAllLinesAsync(Path.Combine(folder, "features.csv"), rows);

        List<string> summary =
        [
            "count,stage,dependencies,boundary_violations,mean_churn,mean_files,mean_modules,composite",
        ];
        Report("registered", dependencies["S0"], withAcceptanceTests: true);
        Report("sensitivity: S0's common folders", withShared, withAcceptanceTests: true);
        Report("sensitivity: no acceptance tests", dependencies["S0"], withAcceptanceTests: false);
        await File.WriteAllLinesAsync(Path.Combine(folder, "maintainability.csv"), summary);

        void AddReach(
            string count,
            string stage,
            StageAssemblies assemblies,
            ModuleMap modules,
            IReadOnlyList<TypeDependency> found
        ) =>
            reach.Add(
                (
                    count,
                    stage,
                    ChangeReach.Of(
                        new ModuleTypeReader(modules, assemblies.References).Read(assemblies.Files),
                        found
                    )
                )
            );

        void Report(string count, IReadOnlyList<TypeDependency> s0, bool withAcceptanceTests)
        {
            var measures = features.ToDictionary(
                stage => stage.Key,
                stage => new Maintainability(
                    (stage.Key == "S0" ? s0 : dependencies[stage.Key]).Count,
                    stage.Value.Average(size =>
                        size.Churn - (withAcceptanceTests ? 0 : size.AcceptanceTestChurn)
                    ),
                    stage.Value.Average(size => size.Files),
                    stage.Value.Average(size => size.Modules.Count)
                )
            );
            var composites = measures.ToDictionary(
                stage => stage.Key,
                stage => stage.Value.CompositeAgainst(measures["S0"])
            );
            Console.WriteLine($"{count}:");
            foreach (var (stage, measure) in measures)
            {
                var violations = (stage == "S0" ? s0 : dependencies[stage]).Count(one =>
                    !one.ThroughContracts
                );
                var line = string.Create(
                    CultureInfo.InvariantCulture,
                    $"{stage},{measure.Dependencies:0},{violations},{measure.Churn:0.0},{measure.Files:0.0},{measure.Modules:0.0},{composites[stage]:0.000}"
                );
                summary.Add($"{count},{line}");
                Console.WriteLine($"  {line}");
            }

            Console.WriteLine(
                $"  H2 {(Maintainability.SupportsH2(composites["S1"], composites["S2"]) ? "supported" : "not supported")}"
            );
        }
    }

    private static async Task WriteReachAsync(
        string file,
        IEnumerable<(string Count, string Stage, ChangeReach Reach)> reach
    )
    {
        List<string> rows = ["count,stage,types,open,open_share,used,used_share,mean_modules"];
        rows.AddRange(
            reach
                .OrderBy(one => one.Count, StringComparer.Ordinal)
                .ThenBy(one => one.Stage, StringComparer.Ordinal)
                .Select(one =>
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"{one.Count},{one.Stage},{one.Reach.Types},{one.Reach.Open},{one.Reach.OpenShare:0.000},{one.Reach.Used},{one.Reach.UsedShare:0.000},{one.Reach.MeanModules:0.000}"
                    )
                )
        );
        await File.WriteAllLinesAsync(file, rows);
        Console.WriteLine("Reach of a change (added analysis):");
        rows.ForEach(row => Console.WriteLine($"  {row}"));
    }

    private static Task WriteDependenciesAsync(
        string file,
        Dictionary<string, IReadOnlyList<TypeDependency>> dependencies
    ) =>
        File.WriteAllLinesAsync(
            file,
            [
                "stage,from_module,from_type,to_module,to_type,through_contracts",
                .. dependencies
                    .OrderBy(stage => stage.Key, StringComparer.Ordinal)
                    .SelectMany(stage =>
                        stage.Value.Select(one =>
                            $"{stage.Key},{one.FromModule},{one.FromType},{one.ToModule},{one.ToType},{(one.ThroughContracts ? "yes" : "no")}"
                        )
                    ),
            ]
        );
}
