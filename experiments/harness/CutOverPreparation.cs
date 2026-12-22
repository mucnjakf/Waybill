using System.Diagnostics;
using System.Text.Json;

namespace Waybill.Harness;

/// <summary>
/// Builds every version that takes part in the cut-overs, and seeds those an extraction starts from with the generator of their own
/// tag. What is there already is kept, so an interrupted preparation continues.
/// </summary>
public static class CutOverPreparation
{
    private static readonly JsonSerializerOptions Indented = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    public static async Task RunAsync(
        string harness,
        IReadOnlyList<Extraction> extractions,
        Budgets budgets
    )
    {
        foreach (var extraction in extractions)
        {
            if (await CommitOfAsync(extraction.Start) != await CommitOfAsync(extraction.From))
            {
                throw new InvalidOperationException(
                    $"{extraction.Name} starts at {extraction.Start}, which is not the commit of {extraction.From}."
                );
            }
        }

        foreach (var tag in Extraction.Versions(extractions))
        {
            var files = VersionFiles.Of(harness, tag);
            if (!File.Exists(files.Images))
            {
                // The build generates new passwords, and a seeded database keeps the old one.
                File.Delete(files.Seed);
                await ImageBuild.RunAsync(tag, tag, files.Compose, files.Env, files.Images);
            }
        }

        foreach (var extraction in extractions)
        {
            await WriteScriptAsync(harness, extraction);
            var files = VersionFiles.Of(harness, extraction.From);
            if (SeedOf(files)?.Shipments != budgets.Shipments)
            {
                await SeedAsync(files, extraction.SeedDatabases, budgets);
            }
        }

        Console.WriteLine($"Prepared {extractions.Count} cut-overs.");
    }

    /// <summary>What the version's seed volume holds, or nothing if it has not been seeded.</summary>
    public static SeedRecord? SeedOf(VersionFiles files) =>
        File.Exists(files.Seed)
            ? JsonSerializer.Deserialize<SeedRecord>(File.ReadAllText(files.Seed), Indented)
            : null;

    private static async Task<string> CommitOfAsync(string tag) =>
        (await Tools.ReadAsync("git", ["rev-parse", $"{tag}^{{commit}}"])).Trim();

    /// <summary>The script as the end tag has it, or the harness's own for the tag that has none.</summary>
    private static async Task WriteScriptAsync(string harness, Extraction extraction)
    {
        var script = extraction.OwnScript is { } own
            ? await File.ReadAllTextAsync(Path.Combine(harness, "cut-over", own))
            : await Tools.ReadAsync("git", ["show", $"{extraction.To}:deploy/cut-over.sh"]);
        await File.WriteAllTextAsync(
            VersionFiles.Of(harness, extraction.To).Script,
            script.ReplaceLineEndings("\n")
        );
    }

    /// <summary>Only the database runs while the generator works, as for the stages (<see cref="Seeding"/>).</summary>
    private static async Task SeedAsync(
        VersionFiles files,
        IReadOnlyList<string> databases,
        Budgets budgets
    )
    {
        File.Delete(files.Seed);
        var system = new CutOverSystem(files);
        await CutOverSystem.DownAsync();
        await DataVolume.RecreateAsync(CutOverSystem.DataVolume);
        var port = Seeding.FreePort();
        await system.ConfigureAsync(budgets, port);
        var clock = Stopwatch.StartNew();
        string commit;
        try
        {
            await system.UpAsync([Stage.Postgres]);
            commit = await Seeding.GenerateAsync(
                files.Tag,
                databases,
                port,
                EnvFile.Read(files.Env)["POSTGRES_PASSWORD"],
                budgets.Shipments
            );
        }
        finally
        {
            await CutOverSystem.DownAsync();
        }

        await DataVolume.ReplaceAsync(CutOverSystem.DataVolume, files.SeedVolume);
        var record = new SeedRecord
        {
            Stage = files.Tag,
            Shipments = budgets.Shipments,
            GeneratorCommit = commit,
            SeededAt = DateTimeOffset.UtcNow,
            Seconds = Math.Round(clock.Elapsed.TotalSeconds, 1),
        };
        await File.WriteAllTextAsync(files.Seed, JsonSerializer.Serialize(record, Indented));
        Console.WriteLine($"Seeded {files.Tag} in {record.Seconds} s; kept as {files.SeedVolume}.");
    }
}
