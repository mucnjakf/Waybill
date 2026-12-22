namespace Waybill.Harness;

/// <summary>
/// What the harness keeps of a version between the replays of the cut-overs, in experiments/harness/stages/cut-over/&lt;tag&gt;. The folder
/// deploy in it stands for that of a checkout of the version, so that the tag's cut-over script runs in it unchanged.
/// </summary>
public sealed record VersionFiles
{
    private VersionFiles(string tag, string folder)
    {
        Tag = tag;
        Folder = folder;
    }

    public string Tag { get; }

    public string Folder { get; }

    private string ComposeFolder => Path.Combine(Folder, "deploy", "compose");

    public string Compose => Path.Combine(ComposeFolder, "docker-compose.yaml");

    public string Env => Path.Combine(ComposeFolder, ".env.Production");

    /// <summary>The harness's settings. Docker Compose reads a file of this name by itself, also when the script calls it.</summary>
    public string Override => Path.Combine(ComposeFolder, "docker-compose.override.yaml");

    public string Script => Path.Combine(Folder, "deploy", "cut-over.sh");

    public string Images => Path.Combine(Folder, "images.json");

    public string Seed => Path.Combine(Folder, "seed-data.json");

    /// <summary>The version's database right after seeding.</summary>
    public string SeedVolume => $"{CutOverSystem.DataVolume}-{Tag}-seed";

    public static VersionFiles Of(string harness, string tag)
    {
        var files = new VersionFiles(tag, Path.Combine(harness, "stages", "cut-over", tag));
        Directory.CreateDirectory(files.ComposeFolder);
        return files;
    }
}
