using System.Text.Json;

namespace Waybill.Harness;

/// <summary>
/// Builds a stage's images from its tag, on the machine that will run them, the way deploy/compose/README.md of the tag says.
/// Every stage builds its images as name:latest, so they are given a name of their own per stage right after the build.
/// </summary>
public static class ImageBuild
{
    private const string Repository = "waybill-harness";
    private static readonly JsonSerializerOptions Indented = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    public static async Task RunAsync(Stage stage)
    {
        var files = await StageFiles.OfAsync(stage);
        await RunAsync(stage.Id, stage.Tag, files.Compose, files.Env, files.Images);
    }

    /// <summary>Builds every image of a checked-out tag, as name:latest, and writes its Compose and env files.</summary>
    public static Task PrepareAsync(Worktree tag) =>
        Tools.ShowAsync(
            "aspire",
            ["do", "prepare-compose", "--output-path", "deploy/compose"],
            tag.Folder
        );

    /// <summary>Builds a tag's images under this id, and keeps its Compose file, its env file with their names, and the build record.</summary>
    public static async Task RunAsync(
        string id,
        string tagName,
        string composeFile,
        string envFile,
        string imagesFile
    )
    {
        await using var tag = await Worktree.OfAsync(tagName);
        Console.WriteLine($"Building {id} from {tagName} ({tag.Commit[..10]}).");
        await PrepareAsync(tag);

        var compose = Path.Combine(tag.Folder, "deploy", "compose");
        var env = EnvFile.Read(Path.Combine(compose, ".env.Production"));
        List<BuiltImage> images = [];
        foreach (
            var (variable, built) in env.Values.Where(setting =>
                setting.Key.EndsWith("_IMAGE", StringComparison.Ordinal)
            )
        )
        {
            var image = $"{Repository}/{built.Split(':')[0]}:{id}";
            await Tools.ReadAsync("docker", ["tag", built, image]);
            var facts = (
                await Tools.ReadAsync(
                    "docker",
                    ["image", "inspect", "--format", "{{.Id}} {{.Architecture}}", image]
                )
            )
                .Trim()
                .Split(' ');
            env.Set(variable, image);
            images.Add(
                new BuiltImage
                {
                    Variable = variable,
                    Image = image,
                    Id = facts[0],
                    Architecture = facts[1],
                }
            );
        }

        File.Copy(Path.Combine(compose, "docker-compose.yaml"), composeFile, overwrite: true);
        env.Write(envFile);
        var record = new BuildRecord
        {
            Stage = id,
            Tag = tagName,
            Commit = tag.Commit,
            BuiltAt = DateTimeOffset.UtcNow,
            Images = images,
        };
        await File.WriteAllTextAsync(imagesFile, JsonSerializer.Serialize(record, Indented));
        foreach (var image in images)
        {
            Console.WriteLine($"  {image.Image}  {image.Architecture}  {image.Id}");
        }
    }
}
