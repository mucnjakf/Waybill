namespace Waybill.Harness;

/// <summary>
/// The database's data, kept in Docker volumes: the seed volume holds the state right after seeding, and before every trial the data
/// volume becomes an exact copy of it (preregistration §6.3, step 1). PostgreSQL must be stopped while either is copied.
/// </summary>
public static class DataVolume
{
    private const string CopyImage = "alpine:3";

    /// <summary>Keeps the freshly seeded data as the stage's seed state.</summary>
    public static Task SnapshotAsync(Stage stage) =>
        ReplaceAsync(stage.DataVolume, stage.SeedVolume);

    /// <summary>Puts the data volume back into the seed state.</summary>
    public static async Task RestoreAsync(Stage stage)
    {
        if (!await ExistsAsync(stage.SeedVolume))
        {
            throw new InvalidOperationException(
                $"{stage.Id} has no seed state yet: run the seed command first."
            );
        }

        await ReplaceAsync(stage.SeedVolume, stage.DataVolume);
    }

    /// <summary>Makes one volume an exact copy of another.</summary>
    public static async Task ReplaceAsync(string from, string to)
    {
        await RecreateAsync(to);
        await CopyAsync(from, to);
    }

    /// <summary>An empty data volume, for the data generator to fill.</summary>
    public static Task EmptyAsync(Stage stage) => RecreateAsync(stage.DataVolume);

    /// <summary>An empty volume of this name, in place of any there was.</summary>
    public static async Task RecreateAsync(string volume)
    {
        if (await ExistsAsync(volume))
        {
            await Tools.ReadAsync("docker", ["volume", "rm", volume]);
        }

        await Tools.ReadAsync("docker", ["volume", "create", volume]);
    }

    private static async Task CopyAsync(string from, string to) =>
        await Tools.ReadAsync(
            "docker",
            [
                "run",
                "--rm",
                "--volume",
                $"{from}:/from:ro",
                "--volume",
                $"{to}:/to",
                CopyImage,
                "cp",
                "-a",
                "/from/.",
                "/to/",
            ]
        );

    private static async Task<bool> ExistsAsync(string volume) =>
        (
            await Tools.ReadAsync(
                "docker",
                ["volume", "ls", "--quiet", "--filter", $"name=^{volume}$"]
            )
        )
            .Trim()
            .Length > 0;
}
