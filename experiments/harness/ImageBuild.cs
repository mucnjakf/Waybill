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
        await using var tag = await Worktree.OfAsync(stage.Tag);
        Console.WriteLine($"Building {stage.Id} from {stage.Tag} ({tag.Commit[..10]}).");
        await Tools.ShowAsync(
            "aspire",
            ["do", "prepare-compose", "--output-path", "deploy/compose"],
            tag.Folder
        );

        var compose = Path.Combine(tag.Folder, "deploy", "compose");
        var env = EnvFile.Read(Path.Combine(compose, ".env.Production"));
        List<BuiltImage> images = [];
        foreach (
            var (variable, built) in env.Values.Where(setting =>
                setting.Key.EndsWith("_IMAGE", StringComparison.Ordinal)
            )
        )
        {
            var image = $"{Repository}/{built.Split(':')[0]}:{stage.Id}";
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

        File.Copy(Path.Combine(compose, "docker-compose.yaml"), files.Compose, overwrite: true);
        env.Write(files.Env);
        var record = new BuildRecord
        {
            Stage = stage.Id,
            Tag = stage.Tag,
            Commit = tag.Commit,
            BuiltAt = DateTimeOffset.UtcNow,
            Images = images,
        };
        await File.WriteAllTextAsync(files.Images, JsonSerializer.Serialize(record, Indented));
        foreach (var image in images)
        {
            Console.WriteLine($"  {image.Image}  {image.Architecture}  {image.Id}");
        }
    }
}
