using Microsoft.EntityFrameworkCore;
using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;
using Waybill.Delivery.Infrastructure.Persistence;
using Waybill.Infrastructure.Tests.Support;

namespace Waybill.Infrastructure.Tests.Persistence;

/// <summary>
/// Delivery's schema is reached two ways: a database the monolith's migrations created hands its
/// pickup slots and delivery jobs over, and a database without them gets new tables. Both must end
/// in the same state, with the key from the jobs to their slots but without the one to the
/// monolith's shipments.
/// </summary>
public sealed class DeliverySchemaTests(PostgresFixture postgres)
{
    /// <summary>The last monolith migration that still owns the pickup slots and delivery jobs.</summary>
    private const string MonolithMigrationOwningDelivery =
        "20261218132002_HandOverPaymentsToBilling";

    private static readonly string[] Tables = ["pickup_slots", "delivery_jobs"];

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public void The_context_maps_only_its_own_schema()
    {
        using var delivery = ModuleContexts.Delivery("Host=localhost;Database=unused");

        delivery
            .Model.GetEntityTypes()
            .Select(entity => entity.GetSchema())
            .Distinct()
            .Should()
            .Equal(DeliveryDbContext.Schema);
    }

    [Fact]
    public async Task Starting_keeps_the_slots_and_jobs_in_the_delivery_schema_only()
    {
        var connectionString = postgres.NewDatabase();
        await using var system = await TestSystem.StartAsync(
            postgres,
            connectionString: connectionString
        );

        foreach (var table in Tables)
        {
            (await TablesNamedAsync(connectionString, table)).Should().Equal($"delivery.{table}");
        }
    }

    [Fact]
    public async Task A_monolith_database_hands_its_slots_and_jobs_over_with_their_rows()
    {
        var connectionString = postgres.NewDatabase();
        var shipment = TestData.ShipmentWithTwoParcels();
        var slotId = PickupSlotId.New(TestData.Now);
        await using (var monolith = ModuleContexts.Monolith(connectionString))
        {
            await monolith.Database.MigrateAsync(MonolithMigrationOwningDelivery, Cancellation);
            monolith.Shipments.Add(shipment);
            await monolith.SaveChangesAsync(Cancellation);
            await monolith.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO waybill.pickup_slots
                    (id, area, date, window_start, window_end, capacity, reserved)
                VALUES ({slotId.Value}, 1, DATE '2026-12-01', TIME '08:00', TIME '10:00', 5, 1);
                INSERT INTO waybill.delivery_jobs
                    (id, shipment_id, tracking_number, area, pickup_slot_id, assigned_courier,
                     created_at, status, picked_up_by, picked_up_at, delivered_at, attempts)
                VALUES (gen_random_uuid(), {shipment.Id.Value}, {shipment.TrackingNumber.Value}, 1,
                    {slotId.Value}, 'C01-1', {TestData.Now}, 'AwaitingPickup', NULL, NULL, NULL,
                    '[]');
                """,
                Cancellation
            );
        }

        await using var system = await TestSystem.StartAsync(
            postgres,
            connectionString: connectionString
        );

        var job = (await system.QueryDeliveryAsync(db => db.DeliveryJobs.ToListAsync(Cancellation)))
            .Should()
            .ContainSingle()
            .Subject;
        job.ShipmentId.Should().Be(shipment.Id);
        job.PickupSlotId.Should().Be(slotId);
        job.Status.Should().Be(DeliveryStatus.AwaitingPickup);
        (
            await system.QueryDeliveryAsync(db =>
                db.PickupSlots.Where(s => s.Id == slotId).Select(s => s.Reserved).SingleAsync()
            )
        )
            .Should()
            .Be(1);
        foreach (var table in Tables)
        {
            (await TablesNamedAsync(connectionString, table)).Should().Equal($"delivery.{table}");
        }
    }

    [Fact]
    public async Task Delivery_alone_creates_the_tables_the_monolith_hands_over()
    {
        var handedOver = postgres.NewDatabase();
        await using (await TestSystem.StartAsync(postgres, connectionString: handedOver)) { }

        var created = postgres.NewDatabase();
        await using (var delivery = ModuleContexts.Delivery(created))
        {
            await delivery.Database.MigrateAsync(Cancellation);
        }

        foreach (var table in Tables)
        {
            (await TablesNamedAsync(created, table)).Should().Equal($"delivery.{table}");
            (await DescribeTableAsync(created, table))
                .Should()
                .Equal(await DescribeTableAsync(handedOver, table), $"{table} is the same");
        }
    }

    private static Task<List<string>> TablesNamedAsync(string connectionString, string table) =>
        SchemaInspector.TablesNamedAsync(connectionString, table, Cancellation);

    private static Task<List<string>> DescribeTableAsync(string connectionString, string table) =>
        SchemaInspector.DescribeTableAsync(
            connectionString,
            DeliveryDbContext.Schema,
            table,
            Cancellation
        );
}
