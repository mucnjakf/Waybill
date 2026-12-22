using System.Diagnostics;
using System.Globalization;

namespace Waybill.Harness;

/// <summary>
/// Measures how long each stage's images take to build (preregistration §4, operational complexity): from a fresh checkout of the
/// tag, with the packages and base images already downloaded. Every round builds each stage once, in a random order.
/// </summary>
public static class BuildTimes
{
    public const string File = "build-times.csv";

    /// <summary>As many builds per stage as docs/deviations.md fixes (22 Dec).</summary>
    public const int Rounds = 5;

    public static async Task RunAsync(string folder, int rounds, int seed)
    {
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, File);
        await System.IO.File.WriteAllTextAsync(file, "round,stage,seconds\n");

        // Not counted: it downloads what is missing and starts the build servers.
        foreach (var stage in Stage.All)
        {
            await BuildAsync(stage);
        }

        var random = new Random(seed);
        for (var round = 1; round <= rounds; round++)
        {
            var stages = Stage.All.ToArray();
            random.Shuffle(stages);
            foreach (var stage in stages)
            {
                var seconds = await BuildAsync(stage);
                var row = string.Create(
                    CultureInfo.InvariantCulture,
                    $"{round},{stage.Id},{seconds:0.0}"
                );
                await System.IO.File.AppendAllTextAsync(file, row + "\n");
                Console.WriteLine(row);
            }
        }
    }

    private static async Task<double> BuildAsync(Stage stage)
    {
        await using var tag = await Worktree.OfAsync(stage.Tag);
        var clock = Stopwatch.StartNew();
        await ImageBuild.PrepareAsync(tag);
        return clock.Elapsed.TotalSeconds;
    }
}
