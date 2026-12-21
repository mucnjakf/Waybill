using System.Diagnostics;
using System.Globalization;
using System.Text.Json;

namespace Waybill.Harness;

/// <summary>
/// FS3: kills the process of the deployable hosting Tracking from outside Docker, as the tags' deploy/compose/README.md describes,
/// because Docker treats <c>docker kill</c> as a manual stop and would not restart the container. Then waits until Docker has
/// restarted it and its health check passes again. The times are Docker's, on the clock k6 runs on as well; the harness's own
/// clock would place the kill late by the time the kill command takes (0.3 s on the laptop).
/// </summary>
public static class Crash
{
    private const string KillImage = "alpine:3";

    /// <summary>What k6 prints when the process is to be killed.</summary>
    public const string Marker = "waybill-fault: kill now";

    private static readonly TimeSpan Poll = TimeSpan.FromMilliseconds(200);

    private static readonly TimeSpan MostToRecover = TimeSpan.FromMinutes(3);

    /// <summary>The container killed in a trial: the only replica, because FS3 runs with one (§5.3).</summary>
    public static string ContainerOf(Stage stage) => $"{stage.Project}-{stage.TrackingHost}-1";

    public static async Task<FaultRecord> RunAsync(Stage stage)
    {
        var container = ContainerOf(stage);
        var before = await StateAsync(container);
        await Tools.ReadAsync(
            "docker",
            ["run", "--rm", "--pid=host", "--privileged", KillImage, "kill", "-9", before.Pid]
        );
        Console.WriteLine($"FS3: killed the process of {container}.");

        var clock = Stopwatch.StartNew();
        var after = before;
        while (
            clock.Elapsed < MostToRecover
            && !(after.StartedAt != before.StartedAt && after.Health == "healthy")
        )
        {
            await Task.Delay(Poll);
            after = await StateAsync(container);
        }

        var restartedAt =
            after.StartedAt == before.StartedAt ? (DateTimeOffset?)null : Time(after.StartedAt);
        var healthyAt = restartedAt is null
            ? null
            : after
                .HealthLog.Where(check => check.ExitCode == 0 && check.Start >= restartedAt)
                .Select(check => (DateTimeOffset?)check.End)
                .Min();
        Console.WriteLine(
            healthyAt is null
                ? $"FS3: {container} was not healthy again within {MostToRecover.TotalMinutes} minutes."
                : string.Create(
                    CultureInfo.InvariantCulture,
                    $"FS3: {container} restarted {(restartedAt!.Value - Time(after.FinishedAt)).TotalSeconds:0.0} s after the kill, healthy after {(healthyAt.Value - Time(after.FinishedAt)).TotalSeconds:0.0} s."
                )
        );
        return new FaultRecord
        {
            Fault = Fault.Fs3.ToString(),
            Container = container,
            ExitedAt = restartedAt is null ? null : Time(after.FinishedAt),
            RestartedAt = restartedAt,
            HealthyAt = healthyAt,
        };
    }

    private static DateTimeOffset Time(string docker) =>
        DateTimeOffset.Parse(docker, CultureInfo.InvariantCulture);

    private static async Task<ContainerState> StateAsync(string container)
    {
        var json = await Tools.ReadAsync(
            "docker",
            ["inspect", "--format", "{{json .State}}", container]
        );
        using var state = JsonDocument.Parse(json);
        var root = state.RootElement;
        var health = root.TryGetProperty("Health", out var found) ? found : (JsonElement?)null;
        return new ContainerState(
            root.GetProperty("Pid").GetInt32().ToString(CultureInfo.InvariantCulture),
            root.GetProperty("StartedAt").GetString() ?? "",
            root.GetProperty("FinishedAt").GetString() ?? "",
            health?.GetProperty("Status").GetString() ?? "",
            [
                .. health
                    ?.GetProperty("Log")
                    .EnumerateArray()
                    .Select(check => new HealthCheck(
                        Time(check.GetProperty("Start").GetString() ?? ""),
                        Time(check.GetProperty("End").GetString() ?? ""),
                        check.GetProperty("ExitCode").GetInt32()
                    ))
                    ?? [],
            ]
        );
    }

    private sealed record ContainerState(
        string Pid,
        string StartedAt,
        string FinishedAt,
        string Health,
        IReadOnlyList<HealthCheck> HealthLog
    );

    private sealed record HealthCheck(DateTimeOffset Start, DateTimeOffset End, int ExitCode);
}
