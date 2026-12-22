using System.Text.Json;
using System.Text.Json.Nodes;

namespace Waybill.Harness;

/// <summary>
/// The system during a cut-over: the Compose project of the tags' own files, called the same way as their cut-over scripts call it, so
/// that the script finds the containers. The versions share the project, and one volume holds the database.
/// </summary>
public sealed class CutOverSystem(VersionFiles files)
{
    /// <summary>The project's name in the Compose files of every tag.</summary>
    public const string Project = "waybill";

    public const string DataVolume = "waybill-cut-over-data";

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    /// <summary>Starts the version, or only some of its services, and returns once every one is healthy.</summary>
    public Task UpAsync(IReadOnlyList<string> services) =>
        Tools.ShowAsync(
            "docker",
            [.. Arguments, "up", "--detach", "--wait", .. services],
            files.Folder
        );

    public Task<string> StatusAsync() =>
        Tools.ReadAsync(
            "docker",
            [.. Arguments, "ps", "--format", "table {{.Service}}\t{{.Image}}\t{{.Status}}"],
            files.Folder
        );

    /// <summary>Removes whatever runs in the project, whichever version it is, with the broker's volume.</summary>
    public static Task DownAsync() =>
        Tools.ShowAsync(
            "docker",
            ["compose", "--project-name", Project, "down", "--volumes", "--remove-orphans"]
        );

    /// <summary>
    /// Writes the harness's settings: the tiers' CPUs and memory (preregistration §6.2), PostgreSQL's connection limit and the data
    /// volume. They are the same for the containers both versions have, so that the cut-over does not replace the database.
    /// A port is given only while seeding, for the data generator.
    /// </summary>
    public async Task ConfigureAsync(Budgets budgets, int? databasePort = null)
    {
        var json = await Tools.ReadAsync(
            "docker",
            [
                "compose",
                "--file",
                files.Compose,
                "--env-file",
                files.Env,
                "config",
                "--format",
                "json",
            ]
        );
        var services = JsonNode.Parse(json)?["services"]?.AsObject()
            ?? throw new InvalidDataException($"The Compose file of {files.Tag} has no services.");
        var cpus = new CpuPlan(budgets.Tiers);
        var applications = services.Count(service => TierOf(service.Key) == Tier.Application);
        var overlay = new JsonObject();
        foreach (var (name, _) in services)
        {
            var tier = TierOf(name);
            var memory =
                name == Stage.Broker ? budgets.BrokerMemoryMiB
                : tier == Tier.Application ? budgets.Tiers.Application.MemoryMiB / applications
                : budgets.Tiers.Of(tier).MemoryMiB;
            var settings = new JsonObject
            {
                ["cpuset"] = cpus.CpusetOf(tier),
                ["mem_limit"] = $"{memory}m",
            };
            if (name == Stage.Postgres)
            {
                settings["command"] = new JsonArray(
                    "postgres",
                    "-c",
                    $"max_connections={budgets.PostgresMaxConnections}"
                );
                settings["volumes"] = new JsonArray("data:/var/lib/postgresql");
                if (databasePort is { } port)
                {
                    settings["ports"] = new JsonArray($"127.0.0.1:{port}:5432");
                }
            }

            overlay[name] = settings;
        }

        var file = new JsonObject
        {
            ["services"] = overlay,
            ["volumes"] = new JsonObject
            {
                ["data"] = new JsonObject { ["external"] = true, ["name"] = DataVolume },
            },
        };
        await File.WriteAllTextAsync(files.Override, file.ToJsonString(Indented));
    }

    private static Tier TierOf(string service) =>
        service == Stage.Gateway ? Tier.Gateway
        : service is Stage.Postgres or Stage.Broker ? Tier.Data
        : Stage.MockServices.Contains(service) ? Tier.Monitoring
        : Tier.Application;

    /// <summary>As in the tags' cut-over scripts, which run in the version's folder.</summary>
    private static IReadOnlyList<string> Arguments { get; } =
    [
        "compose",
        "--project-directory",
        "deploy/compose",
        "--env-file",
        "deploy/compose/.env.Production",
    ];
}
