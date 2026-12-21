namespace Waybill.Harness;

/// <summary>One stage of the migration as its final tag deploys it, and which tier each of its containers belongs to.</summary>
public sealed record Stage
{
    /// <summary>s0, s1 or s2.</summary>
    public required string Id { get; init; }

    /// <summary>The tag the stage is built from. The harness never changes it.</summary>
    public required string Tag { get; init; }

    /// <summary>The application tier (preregistration §6.2).</summary>
    public required IReadOnlyList<AppProcess> Processes { get; init; }

    /// <summary>The deployable that hosts Tracking, scaled in the scalability scenario (preregistration §5.3).</summary>
    public required string TrackingHost { get; init; }

    /// <summary>The data tier: database and broker.</summary>
    public required IReadOnlyList<string> DataServices { get; init; }

    /// <summary>The databases the data generator fills, by the name of their connection string.</summary>
    public required IReadOnlyList<string> SeedDatabases { get; init; }

    /// <summary>The shipments table, from which the pools of tracking numbers and shipments are exported.</summary>
    public required TableLocation ShipmentsTables { get; init; }

    /// <summary>The delivery jobs and pickup slots, from which the pools of pickups, cancellations, attempts and slots are exported.</summary>
    public required TableLocation DeliveryTables { get; init; }

    public const string Gateway = "gateway";
    public const string Postgres = "postgres";
    public const string Broker = "rabbitmq";

    /// <summary>The mock providers share the tier with monitoring (preregistration §6.2).</summary>
    public static readonly IReadOnlyList<string> MockServices = ["external-systems"];

    public static Stage S0 { get; } =
        new()
        {
            Id = "s0",
            Tag = "s0-final",
            Processes = [AppProcess.WithoutMessaging("api", "waybill")],
            TrackingHost = "api",
            DataServices = [Postgres],
            SeedDatabases = ["waybill"],
            ShipmentsTables = new("waybill", "waybill"),
            DeliveryTables = new("waybill", "waybill"),
        };

    public static Stage S1 { get; } =
        new()
        {
            Id = "s1",
            Tag = "s1-final",
            Processes = [AppProcess.WithMessaging("api", "waybill")],
            TrackingHost = "api",
            DataServices = [Postgres],
            SeedDatabases = ["waybill"],
            ShipmentsTables = new("waybill", "shipments"),
            DeliveryTables = new("waybill", "delivery"),
        };

    public static Stage S2 { get; } =
        new()
        {
            Id = "s2",
            Tag = "s2-final",
            Processes =
            [
                AppProcess.WithMessaging("shipments", "shipments"),
                AppProcess.WithMessaging("notifications", "notifications"),
                AppProcess.WithMessaging("tracking", "tracking"),
                AppProcess.WithoutMessaging("pricing", "pricing"),
                AppProcess.WithMessaging("billing", "billing"),
                AppProcess.WithMessaging("delivery", "delivery"),
            ],
            TrackingHost = "tracking",
            DataServices = [Postgres, Broker],
            SeedDatabases =
            [
                "shipments",
                "notifications",
                "tracking",
                "pricing",
                "billing",
                "delivery",
            ],
            ShipmentsTables = new("shipments", "shipments"),
            DeliveryTables = new("delivery", "delivery"),
        };

    public static IReadOnlyList<Stage> All { get; } = [S0, S1, S2];

    /// <summary>The stage with this id, or nothing if there is none.</summary>
    public static Stage? Find(string id) => All.FirstOrDefault(stage => stage.Id == id);

    /// <summary>The Compose project, so that a stage's containers, network and volumes are named after it.</summary>
    public string Project => $"waybill-{Id}";

    /// <summary>The volume the database works on during a trial.</summary>
    public string DataVolume => $"{Project}-data";

    /// <summary>The seeded state, copied into the data volume before every trial.</summary>
    public string SeedVolume => $"{Project}-seed";

    /// <summary>The tier a container of this stage belongs to.</summary>
    public Tier? TierOf(string service) =>
        service == Gateway ? Tier.Gateway
        : Processes.Any(process => process.Service == service) ? Tier.Application
        : DataServices.Contains(service) ? Tier.Data
        : MockServices.Contains(service) || Monitoring.Services.Contains(service) ? Tier.Monitoring
        : null;
}
