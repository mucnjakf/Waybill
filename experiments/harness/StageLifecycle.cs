namespace Waybill.Harness;

/// <summary>Starts a stage for a trial from its seed state (preregistration §6.3, steps 1 and 2), and takes it down again.</summary>
public static class StageLifecycle
{
    public static async Task UpAsync(Stage stage, Budgets budgets, int trackingReplicas)
    {
        if (trackingReplicas < 1 || trackingReplicas > budgets.MaxTrackingReplicas)
        {
            throw new ArgumentOutOfRangeException(
                nameof(trackingReplicas),
                trackingReplicas,
                $"Between 1 and {budgets.MaxTrackingReplicas}."
            );
        }

        var files = (await StageFiles.OfAsync(stage)).Built(stage);
        var compose = new Compose(stage, files);
        await compose.DownAsync();
        await DataVolume.RestoreAsync(stage);
        await Overlay.WriteAsync(stage, files, budgets, trackingReplicas);
        await compose.UpAsync([], []);
        Console.Write(await compose.StatusAsync());
    }

    public static async Task DownAsync(Stage stage) =>
        await new Compose(stage, await StageFiles.OfAsync(stage)).DownAsync();
}
