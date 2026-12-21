using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace Waybill.Harness;

/// <summary>
/// Seeds a stage once, with the data generator of its own tag, and keeps the result as its seed state. Only the database runs while
/// the generator works: in S2, Pricing would create its tariffs on its first start, and the generator refuses a database that holds data.
/// </summary>
public static class Seeding
{
    private static readonly JsonSerializerOptions Indented = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
    };

    public static async Task RunAsync(Stage stage, Budgets budgets)
    {
        var files = (await StageFiles.OfAsync(stage)).Built(stage);
        var compose = new Compose(stage, files);
        await compose.DownAsync();
        await DataVolume.EmptyAsync(stage);

        var port = FreePort();
        await Overlay.WriteAsync(stage, files, budgets, trackingReplicas: 1);
        await Overlay.WriteSeedAsync(files, port);
        await compose.UpAsync([files.SeedOverlay], [Stage.Postgres]);

        var clock = Stopwatch.StartNew();
        await using var tag = await Worktree.OfAsync(stage.Tag);
        try
        {
            var password = EnvFile.Read(files.Env)["POSTGRES_PASSWORD"];
            List<string> arguments =
            [
                "run",
                "--project",
                "tools/Waybill.DataGenerator",
                "--configuration",
                "Release",
                "--",
            ];
            arguments.AddRange(
                stage.SeedDatabases.Select(database =>
                    $"--ConnectionStrings:{database}=Host=127.0.0.1;Port={port};Username=postgres;Password={password};Database={database}"
                )
            );
            arguments.Add($"--DataSet:Shipments={budgets.Shipments}");
            Console.WriteLine(
                $"Seeding {stage.Id} with {budgets.Shipments} shipments, by the generator of {stage.Tag}."
            );
            await Tools.ShowAsync("dotnet", arguments, tag.Folder);
        }
        finally
        {
            await compose.DownAsync();
            File.Delete(files.SeedOverlay);
        }

        await DataVolume.SnapshotAsync(stage);
        var record = new SeedRecord
        {
            Stage = stage.Id,
            Shipments = budgets.Shipments,
            GeneratorCommit = tag.Commit,
            SeededAt = DateTimeOffset.UtcNow,
            Seconds = Math.Round(clock.Elapsed.TotalSeconds, 1),
        };
        await File.WriteAllTextAsync(files.Seed, JsonSerializer.Serialize(record, Indented));
        Console.WriteLine($"Seeded {stage.Id} in {record.Seconds} s; kept as {stage.SeedVolume}.");
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
