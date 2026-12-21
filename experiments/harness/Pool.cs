namespace Waybill.Harness;

/// <summary>
/// One pool of identifiers the workload draws from (preregistration §5.2), as a query on the seed state. A pool's rows are shuffled
/// with a fixed seed, so that consecutive requests do not walk the tables in the order the rows were written.
/// </summary>
public sealed record Pool
{
    /// <summary>The seed of the data set, reused for the shuffle so that every stage gets the same order.</summary>
    public const int Seed = 20261128;

    /// <summary>The first bookable date, as the data generator and the Delivery service have it.</summary>
    private const string FirstBookableDate = "2027-01-04";

    private Pool(string name, string database, string sql, bool shuffled)
    {
        Name = name;
        Database = database;
        Sql = sql;
        Shuffled = shuffled;
    }

    public string Name { get; }

    public string Database { get; }

    public string Sql { get; }

    public bool Shuffled { get; }

    /// <summary>The file the workload reads, one row per line.</summary>
    public string File => $"{Name}.csv";

    /// <summary>The awaiting-pickup pool, which confirmed pickups take from its start and cancellations from its end.</summary>
    public const string AwaitingPickup = "awaiting-pickup";

    public const string InTransit = "in-transit";

    public const string Slots = "slots";

    public static IReadOnlyList<Pool> Of(Stage stage)
    {
        var shipments = stage.ShipmentsTables;
        var delivery = stage.DeliveryTables;
        return
        [
            Shuffle(
                "tracking-numbers",
                shipments.Database,
                $"SELECT tracking_number FROM {shipments.Table("shipments")} ORDER BY id"
            ),
            Shuffle(
                "shipments",
                shipments.Database,
                $"SELECT id FROM {shipments.Table("shipments")} ORDER BY id"
            ),
            Shuffle(
                AwaitingPickup,
                delivery.Database,
                $"SELECT shipment_id, assigned_courier FROM {delivery.Table("delivery_jobs")} WHERE status = 'AwaitingPickup' ORDER BY shipment_id"
            ),
            Shuffle(
                InTransit,
                delivery.Database,
                $"SELECT shipment_id FROM {delivery.Table("delivery_jobs")} WHERE status = 'PickedUp' ORDER BY shipment_id"
            ),
            Keep(
                Slots,
                delivery.Database,
                $"SELECT id, area, capacity - reserved FROM {delivery.Table("pickup_slots")} WHERE date >= DATE '{FirstBookableDate}' ORDER BY area, date, window_start"
            ),
        ];
    }

    private static Pool Shuffle(string name, string database, string sql) =>
        new(name, database, sql, shuffled: true);

    private static Pool Keep(string name, string database, string sql) =>
        new(name, database, sql, shuffled: false);
}
