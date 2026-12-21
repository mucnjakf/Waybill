namespace Waybill.Harness;

/// <summary>
/// What the harness keeps of a stage between its commands, in experiments/harness/stages/&lt;stage&gt;. Git ignores the folder,
/// because the env file holds the generated passwords.
/// </summary>
public sealed record StageFiles
{
    private StageFiles(string folder) => Folder = folder;

    public string Folder { get; }

    /// <summary>experiments/harness, which holds the workload and the results of the trials.</summary>
    public string Harness => Path.GetFullPath(Path.Combine(Folder, "..", ".."));

    /// <summary>The Compose file generated from the tag's AppHost, as the tag has it.</summary>
    public string Compose => Path.Combine(Folder, "docker-compose.yaml");

    /// <summary>The generated passwords and ports, with the image names of this stage.</summary>
    public string Env => Path.Combine(Folder, "stage.env");

    /// <summary>The second Compose file: CPU pools, memory limits, pool sizes, the data volume.</summary>
    public string Overlay => Path.Combine(Folder, "harness.json");

    /// <summary>Only while seeding: the database's port on this machine, for the data generator.</summary>
    public string SeedOverlay => Path.Combine(Folder, "seed.json");

    /// <summary>The images, the commit they were built from, and the architecture they were built for.</summary>
    public string Images => Path.Combine(Folder, "images.json");

    /// <summary>The size of the data set in the seed volume, and the generator's commit.</summary>
    public string Seed => Path.Combine(Folder, "seed-data.json");

    /// <summary>The pools of identifiers the workload draws from, exported from the seed state.</summary>
    public string Pools => Path.Combine(Folder, "pools");

    /// <summary>The size and digest of every pool, to show that every stage gets the same requests.</summary>
    public string PoolRecord => Path.Combine(Folder, "pools.json");

    /// <summary>Only while the stage runs from its seed state and no trial has run on it yet.</summary>
    public string Fresh => Path.Combine(Folder, "fresh.json");

    public static async Task<StageFiles> OfAsync(Stage stage)
    {
        var repository = (await Tools.ReadAsync("git", ["rev-parse", "--show-toplevel"])).Trim();
        var folder = Path.Combine(repository, "experiments", "harness", "stages", stage.Id);
        Directory.CreateDirectory(folder);
        return new StageFiles(folder);
    }

    /// <summary>Fails with a hint if the stage has not been built yet.</summary>
    public StageFiles Built(Stage stage) =>
        File.Exists(Compose) && File.Exists(Env)
            ? this
            : throw new InvalidOperationException(
                $"{stage.Id} is not built yet: run the build command first."
            );
}
