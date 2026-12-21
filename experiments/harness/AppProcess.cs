namespace Waybill.Harness;

/// <summary>An application container of a stage, and how many database connections one replica of it can open.</summary>
public sealed record AppProcess
{
    private AppProcess(string service, string database, int pools, int extraConnections)
    {
        Service = service;
        Database = database;
        Pools = pools;
        ExtraConnections = extraConnections;
    }

    /// <summary>The service's name in the stage's Compose file.</summary>
    public string Service { get; }

    /// <summary>The database its connection string names.</summary>
    public string Database { get; }

    /// <summary>Connection pools of the configured size: Entity Framework's, and the messaging library's if it has one.</summary>
    public int Pools { get; }

    /// <summary>Connections outside the pools: the messaging library holds one for its lock.</summary>
    public int ExtraConnections { get; }

    /// <summary>A process that only uses Entity Framework.</summary>
    public static AppProcess WithoutMessaging(string service, string database) =>
        new(service, database, pools: 1, extraConnections: 0);

    /// <summary>A process with a durable messaging library beside Entity Framework (PLAN decision 15).</summary>
    public static AppProcess WithMessaging(string service, string database) =>
        new(service, database, pools: 2, extraConnections: 1);

    /// <summary>The most connections one replica can open with this pool size.</summary>
    public int ConnectionsAt(int poolSize) => Pools * poolSize + ExtraConnections;
}
