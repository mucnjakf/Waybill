using System.Text.Json.Nodes;

namespace Waybill.Harness;

/// <summary>
/// The monitoring a trial runs with, in the monitoring tier beside the mock providers (preregistration §6.2, §6.5): cAdvisor for every
/// container's CPU and memory, the OpenTelemetry Collector for the services' metrics, traces and logs, and Prometheus, which scrapes
/// cAdvisor every second and receives the services' metrics from the collector. Their configuration is part of the second Compose file,
/// so no folder of this machine is shared with them. The services only get the endpoint they already read.
/// </summary>
public static class Monitoring
{
    public const string Cadvisor = "cadvisor";
    public const string Prometheus = "prometheus";
    public const string Collector = "otel-collector";

    public const string CadvisorImage = "ghcr.io/google/cadvisor:v0.61.1";
    public const string PrometheusImage = "prom/prometheus:v3.17.0";
    public const string CollectorImage = "otel/opentelemetry-collector-contrib:0.167.0";

    /// <summary>Where the collector writes the traces and logs, inside its container.</summary>
    public const string TelemetryFolder = "/telemetry";

    /// <summary>cAdvisor's housekeeping and Prometheus's scrape interval; a gap of more than 10 s excludes a trial (§6.4).</summary>
    private const string Interval = "1s";

    /// <summary>The services export their metrics every 5 s instead of the default 60 s.</summary>
    private const string MetricExportMilliseconds = "5000";

    public static IReadOnlyList<string> Services { get; } = [Cadvisor, Prometheus, Collector];

    public static IReadOnlyList<string> Images { get; } =
    [CadvisorImage, PrometheusImage, CollectorImage];

    /// <summary>
    /// Added to the environment of the gateway and every application process. The tags' Compose files name no service, so every
    /// process would report as unknown_service:dotnet.
    /// </summary>
    public static IReadOnlyDictionary<string, string> TelemetryEnvironment(string service) =>
        new Dictionary<string, string>
        {
            ["OTEL_EXPORTER_OTLP_ENDPOINT"] = $"http://{Collector}:4317",
            ["OTEL_METRIC_EXPORT_INTERVAL"] = MetricExportMilliseconds,
            ["OTEL_SERVICE_NAME"] = service,
        };

    /// <summary>The settings of a monitoring service, before its CPUs and memory are added.</summary>
    public static JsonObject ServiceOf(string name) =>
        name switch
        {
            Cadvisor => new JsonObject
            {
                ["image"] = CadvisorImage,
                ["privileged"] = true,
                ["volumes"] = new JsonArray(
                    "/:/rootfs:ro",
                    "/var/run:/var/run:ro",
                    "/sys:/sys:ro",
                    "/var/lib/docker/:/var/lib/docker:ro"
                ),
                ["command"] = new JsonArray(
                    "--docker_only=true",
                    $"--housekeeping_interval={Interval}",
                    "--allow_dynamic_housekeeping=false",
                    "--enable_metrics=cpu,memory",
                    "--store_container_labels=false",
                    "--whitelisted_container_labels=com.docker.compose.project,com.docker.compose.service"
                ),
            },
            Prometheus => new JsonObject
            {
                ["image"] = PrometheusImage,
                ["command"] = new JsonArray(
                    "--config.file=/etc/prometheus/prometheus.yml",
                    "--storage.tsdb.path=/prometheus",
                    "--web.enable-otlp-receiver"
                ),
                ["configs"] = new JsonArray(
                    new JsonObject
                    {
                        ["source"] = Prometheus,
                        ["target"] = "/etc/prometheus/prometheus.yml",
                    }
                ),
                ["depends_on"] = new JsonArray(Cadvisor),
            },
            Collector => new JsonObject
            {
                ["image"] = CollectorImage,
                // The files go to an anonymous volume, which only root may write to.
                ["user"] = "0",
                ["command"] = new JsonArray("--config=/etc/otelcol/config.yaml"),
                ["configs"] = new JsonArray(
                    new JsonObject
                    {
                        ["source"] = Collector,
                        ["target"] = "/etc/otelcol/config.yaml",
                    }
                ),
                ["volumes"] = new JsonArray(TelemetryFolder),
                ["depends_on"] = new JsonArray(Prometheus),
            },
            _ => throw new ArgumentOutOfRangeException(nameof(name), name, null),
        };

    /// <summary>The configuration files, as Compose configs with their content inline.</summary>
    public static JsonObject Configs() =>
        new()
        {
            [Prometheus] = new JsonObject
            {
                ["content"] = $$"""
                    global:
                      scrape_interval: {{Interval}}
                      scrape_timeout: {{Interval}}
                    storage:
                      tsdb:
                        out_of_order_time_window: 10m
                    scrape_configs:
                      - job_name: {{Cadvisor}}
                        static_configs:
                          - targets: ["{{Cadvisor}}:8080"]
                    """,
            },
            [Collector] = new JsonObject
            {
                ["content"] = $$"""
                    receivers:
                      otlp:
                        protocols:
                          grpc:
                            endpoint: 0.0.0.0:4317
                    # Every process is named by its address on the stage's network, so that the replicas of a scaled service keep
                    # their metrics apart: Compose cannot give replicas different settings. No processor before this one may drop
                    # the connection's context.
                    processors:
                      resource/instance:
                        attributes:
                          - key: service.instance.id
                            from_context: client.address
                            action: upsert
                    exporters:
                      otlp_http/prometheus:
                        endpoint: http://{{Prometheus}}:9090/api/v1/otlp
                        tls:
                          insecure: true
                      file/traces:
                        path: {{TelemetryFolder}}/traces.jsonl.zst
                        compression: zstd
                      file/logs:
                        path: {{TelemetryFolder}}/logs.jsonl.zst
                        compression: zstd
                    service:
                      pipelines:
                        metrics:
                          receivers: [otlp]
                          processors: [resource/instance]
                          exporters: [otlp_http/prometheus]
                        traces:
                          receivers: [otlp]
                          processors: [resource/instance]
                          exporters: [file/traces]
                        logs:
                          receivers: [otlp]
                          processors: [resource/instance]
                          exporters: [file/logs]
                    """,
            },
        };
}
