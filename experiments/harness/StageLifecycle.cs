using System.Diagnostics;
using System.Text.Json;

namespace Waybill.Harness;

/// <summary>Starts a stage for a trial from its seed state (preregistration §6.3, steps 1 and 2), and takes it down again.</summary>
public static class StageLifecycle
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static async Task UpAsync(Stage stage, Budgets budgets, TrackingSetup tracking)
    {
        if (tracking.Replicas < 1 || tracking.Replicas > budgets.MaxTrackingReplicas)
        {
            throw new ArgumentOutOfRangeException(
                nameof(tracking),
                tracking.Replicas,
                $"Between 1 and {budgets.MaxTrackingReplicas}."
            );
        }

        // One stage at a time: they publish the same ports, and a trial must have the machine to itself, also without the load of a
        // trial that was interrupted (seen on the laptop, 21 Dec: its k6 ran on into the next attempt).
        foreach (var other in Stage.All)
        {
            await LoadRun.RemoveAsync(other);
            if (other != stage)
            {
                await DownAsync(other);
            }
        }

        var files = (await StageFiles.OfAsync(stage)).Built(stage);
        var compose = new Compose(stage, files);
        await compose.DownAsync();
        await DataVolume.RestoreAsync(stage);
        await Overlay.WriteAsync(stage, files, budgets, tracking);
        var clock = Stopwatch.StartNew();
        await compose.UpAsync([], []);
        var startSeconds = clock.Elapsed.TotalSeconds;
        await File.WriteAllTextAsync(
            files.Fresh,
            JsonSerializer.Serialize(
                new FreshStart
                {
                    StartedAt = DateTimeOffset.UtcNow,
                    StartSeconds = startSeconds,
                    Tracking = tracking,
                },
                Json
            )
        );
        Console.Write(await compose.StatusAsync());
    }

    public static async Task DownAsync(Stage stage) =>
        await new Compose(stage, await StageFiles.OfAsync(stage)).DownAsync();
}
