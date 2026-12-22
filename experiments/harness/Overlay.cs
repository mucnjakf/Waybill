using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Waybill.Harness;

/// <summary>
/// The second Compose file of a trial (PLAN §18, H-01). It adds what the tag leaves open and changes nothing else: every container gets
/// its tier's CPUs and its share of the tier's memory, every application process its connection pool size, PostgreSQL its connection
/// limit and the data volume, and the deployable hosting Tracking its number of replicas. It also adds the monitoring, and gives the
/// gateway and every application process the endpoint to send their telemetry to.
/// </summary>
public static class Overlay
{
    private const string ConnectionString = "ConnectionStrings__waybill";
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    public static async Task WriteAsync(
        Stage stage,
        StageFiles files,
        Budgets budgets,
        TrackingSetup tracking
    )
    {
        var trackingReplicas = tracking.Replicas;
        var model = await new Compose(stage, files).ModelAsync();
        var services = model["services"]?.AsObject()
            ?? throw new InvalidDataException("The stage's Compose file has no services.");
        var cpus = new CpuPlan(budgets.Tiers);
        var containers = ContainersPerTier(
            stage,
            services.Select(service => service.Key).Concat(Monitoring.Services),
            trackingReplicas
        );

        var overlay = new JsonObject();
        foreach (var (name, service) in services)
        {
            var tier = stage.TierOf(name)
                ?? throw new InvalidDataException(
                    $"{stage.Id} has a service {name} that belongs to no tier."
                );
            var memory =
                name == Stage.Broker
                    ? budgets.BrokerMemoryMiB
                    : budgets.Tiers.Of(tier).MemoryMiB / containers[tier];
            var settings = new JsonObject
            {
                ["cpuset"] = cpus.CpusetOf(tier),
                ["mem_limit"] = $"{memory}m",
            };
            var process = stage.Processes.FirstOrDefault(process => process.Service == name);
            if (process is not null || name == Stage.Gateway)
            {
                var environment = new JsonObject();
                foreach (var (variable, value) in Monitoring.TelemetryEnvironment(name))
                {
                    environment[variable] = value;
                }

                if (process is not null)
                {
                    environment[ConnectionString] = Escaped(
                        WithPoolSize(service, budgets.PoolSizeOf(stage, process))
                    );
                }

                if (name == Stage.Gateway && trackingReplicas > 1)
                {
                    foreach (
                        var (variable, value) in ReplicaDestinations(
                            stage,
                            service,
                            trackingReplicas
                        )
                    )
                    {
                        environment[variable] = value;
                    }
                }

                settings["environment"] = environment;
            }

            if (name == stage.TrackingHost)
            {
                settings["scale"] = trackingReplicas;
                if (tracking.CpusEach is { } quota)
                {
                    settings["cpus"] = quota;
                }
            }

            if (name == Stage.Postgres)
            {
                settings["command"] = new JsonArray(
                    "postgres",
                    "-c",
                    $"max_connections={budgets.PostgresMaxConnections}"
                );
                settings["volumes"] = new JsonArray("data:/var/lib/postgresql");
            }

            overlay[name] = settings;
        }

        // The tag's services share one network of their own; the monitoring joins it.
        var networks = new JsonArray([
            .. (model["networks"]?.AsObject() ?? []).Select(network => (JsonNode?)network.Key),
        ]);
        foreach (var name in Monitoring.Services)
        {
            var settings = Monitoring.ServiceOf(name);
            settings["networks"] = networks.DeepClone();
            settings["cpuset"] = cpus.CpusetOf(Tier.Monitoring);
            settings["mem_limit"] =
                $"{budgets.Tiers.Monitoring.MemoryMiB / containers[Tier.Monitoring]}m";
            overlay[name] = settings;
        }

        var file = new JsonObject
        {
            ["services"] = overlay,
            ["configs"] = Monitoring.Configs(),
            ["volumes"] = new JsonObject
            {
                ["data"] = new JsonObject { ["external"] = true, ["name"] = stage.DataVolume },
            },
        };
        await File.WriteAllTextAsync(files.Overlay, file.ToJsonString(Indented));
    }

    /// <summary>
    /// Each replica of the deployable hosting Tracking as a destination of its own for the gateway's service discovery, by its
    /// container's name. The tag gives the gateway one destination, the service's name, which Docker resolves once per new
    /// connection; the pooled connections then stay with one replica, and the second got about a third of the work (laptop, 21 Dec).
    /// With a destination per replica, the gateway spreads the requests itself (docs/deviations.md, 21 Dec).
    /// </summary>
    private static Dictionary<string, string> ReplicaDestinations(
        Stage stage,
        JsonNode? gateway,
        int replicas
    )
    {
        var first = $"services__{stage.TrackingHost}__http__0";
        var address = new Uri(
            gateway?["environment"]?[first]?.GetValue<string>()
                ?? throw new InvalidDataException($"The gateway has no {first}.")
        );
        return Enumerable
            .Range(0, replicas)
            .ToDictionary(
                replica =>
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"services__{stage.TrackingHost}__http__{replica}"
                    ),
                replica =>
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"{address.Scheme}://{stage.Project}-{stage.TrackingHost}-{replica + 1}:{address.Port}"
                    )
            );
    }

    /// <summary>Only for seeding: the database answers on a free port of this machine, so the data generator can reach it.</summary>
    public static async Task WriteSeedAsync(StageFiles files, int port)
    {
        var file = new JsonObject
        {
            ["services"] = new JsonObject
            {
                [Stage.Postgres] = new JsonObject
                {
                    ["ports"] = new JsonArray($"127.0.0.1:{port}:5432"),
                },
            },
        };
        await File.WriteAllTextAsync(files.SeedOverlay, file.ToJsonString(Indented));
    }

    private static Dictionary<Tier, int> ContainersPerTier(
        Stage stage,
        IEnumerable<string> services,
        int trackingReplicas
    )
    {
        var counts = Enum.GetValues<Tier>().ToDictionary(tier => tier, _ => 0);
        foreach (var service in services)
        {
            if (service != Stage.Broker && stage.TierOf(service) is { } tier)
            {
                counts[tier] += service == stage.TrackingHost ? trackingReplicas : 1;
            }
        }

        return counts;
    }

    private static string WithPoolSize(JsonNode? service, int poolSize)
    {
        var value = service?["environment"]?[ConnectionString]?.GetValue<string>()
            ?? throw new InvalidDataException($"An application process has no {ConnectionString}.");
        return $"{value.TrimEnd(';')};Maximum Pool Size={poolSize.ToString(CultureInfo.InvariantCulture)}";
    }

    /// <summary>Compose would read a $ in a value as the start of a variable.</summary>
    private static string Escaped(string value) =>
        value.Replace("$", "$$", StringComparison.Ordinal);
}
