using Microsoft.EntityFrameworkCore;
using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;
using Waybill.Delivery.Infrastructure.Persistence;
using Waybill.Infrastructure.Tests.Support;
using Waybill.Shipments.Domain;

namespace Waybill.Infrastructure.Tests.Persistence;

/// <summary>
/// Delivery's schema is reached two ways: up to S1 the monolith handed its pickup slots and delivery
/// jobs over, and the service creates new tables in its own database. Both must end in the same state,
/// with the key from the jobs to their slots but without the one to the monolith's shipments. The
/// monolith then drops its copy.
/// </summary>
public sealed class DeliverySchemaTests(PostgresFixture postgres)
{
    /// <summary>The last monolith migration that still owns the pickup slots and delivery jobs.</summary>
    private const string MonolithMigrationOwningDelivery =
        "20261218132002_HandOverPaymentsToBilling";

    /// <summary>The last migration before Delivery became a service.</summary>
    private const string LastMigrationWithDelivery = "20261219145622_DropPayments";

    private static readonly string[] Tables = ["pickup_slots", "delivery_jobs"];

    private static readonly PickupSlotId Slot = PickupSlotId.New(TestData.Now);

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
    public async Task A_monolith_database_hands_its_slots_and_jobs_over_with_their_rows()
    {
        var shipment = TestData.ShipmentWithTwoParcels();

        var connectionString = await HandedOverDatabaseAsync(shipment);

        await using var delivery = ModuleContexts.Delivery(connectionString);
        var job = (await delivery.DeliveryJobs.ToListAsync(Cancellation))
            .Should()
            .ContainSingle()
            .Subject;
        job.ShipmentId.Should().Be(shipment.Id);
        job.PickupSlotId.Should().Be(Slot);
        job.Status.Should().Be(DeliveryStatus.AwaitingPickup);
        (await delivery.PickupSlots.SingleAsync(Cancellation)).Reserved.Should().Be(1);
        foreach (var table in Tables)
        {
            (await TablesNamedAsync(connectionString, table)).Should().Equal($"delivery.{table}");
        }
    }

    [Fact]
    public async Task The_service_creates_the_tables_the_monolith_handed_over()
    {
        var handedOver = await HandedOverDatabaseAsync(TestData.ShipmentWithTwoParcels());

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

    [Fact]
    public async Task The_monolith_drops_its_copy_and_keeps_its_shipments()
    {
        var shipment = TestData.ShipmentWithTwoParcels();
        var connectionString = await HandedOverDatabaseAsync(shipment);

        await using var monolith = ModuleContexts.Shipments(connectionString);
        await monolith.Database.MigrateAsync(Cancellation);

        (
            await SchemaInspector.TablesInSchemaAsync(
                connectionString,
                DeliveryDbContext.Schema,
                Cancellation
            )
        )
            .Should()
            .BeEmpty();
        (await monolith.Shipments.SingleAsync(Cancellation)).Id.Should().Be(shipment.Id);
    }

    [Fact]
    public async Task A_new_database_of_Shipments_holds_no_slots_and_no_jobs()
    {
        var connectionString = postgres.NewDatabase();
        await using var monolith = ModuleContexts.Shipments(connectionString);

        await monolith.Database.MigrateAsync(Cancellation);

        foreach (var table in Tables)
        {
            (await TablesNamedAsync(connectionString, table)).Should().BeEmpty();
        }
    }

    /// <summary>
    /// A database of the version before: the monolith left a slot and the delivery job of the shipment
    /// in it, and the Delivery module took them over.
    /// </summary>
    private async Task<string> HandedOverDatabaseAsync(Shipment shipment)
    {
        var connectionString = postgres.NewDatabase();
        await using var monolith = ModuleContexts.Shipments(connectionString);
        await monolith.MigrateMonolithToAsync(
            MonolithMigrationOwningDelivery,
            [shipment],
            Cancellation
        );
        await monolith.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO waybill.pickup_slots
                (id, area, date, window_start, window_end, capacity, reserved)
            VALUES ({Slot.Value}, 1, DATE '2026-12-01', TIME '08:00', TIME '10:00', 5, 1);
            INSERT INTO waybill.delivery_jobs
                (id, shipment_id, tracking_number, area, pickup_slot_id, assigned_courier,
                 created_at, status, picked_up_by, picked_up_at, delivered_at, attempts)
            VALUES (gen_random_uuid(), {shipment.Id.Value}, {shipment.TrackingNumber.Value}, 1,
                {Slot.Value}, 'C01-1', {TestData.Now}, 'AwaitingPickup', NULL, NULL, NULL,
                '[]');
            """,
            Cancellation
        );
        await monolith.Database.MigrateAsync(LastMigrationWithDelivery, Cancellation);

        await using var delivery = ModuleContexts.Delivery(connectionString);
        await delivery.Database.MigrateAsync(Cancellation);
        return connectionString;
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
