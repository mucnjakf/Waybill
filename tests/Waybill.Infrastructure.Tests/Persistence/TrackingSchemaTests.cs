using Microsoft.EntityFrameworkCore;
using Waybill.Infrastructure.Tests.Support;
using Waybill.Shipments.Domain;
using Waybill.Tracking.Infrastructure.Persistence;

namespace Waybill.Infrastructure.Tests.Persistence;

/// <summary>
/// Tracking's schema is reached two ways: up to S1 the monolith handed its tracking events over, and
/// the service creates a new table in its own database. Both must end in the same state, without the
/// foreign key to the monolith's shipments. The monolith then drops its copy.
/// </summary>
public sealed class TrackingSchemaTests(PostgresFixture postgres)
{
    /// <summary>The last monolith migration that still owns the tracking events.</summary>
    private const string MonolithMigrationOwningTrackingEvents =
        "20261218114232_HandOverTariffsToPricing";

    /// <summary>The last migration before Tracking became a service.</summary>
    private const string LastMigrationWithTracking = "20261219133403_DropNotifications";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public void The_context_maps_only_its_own_schema()
    {
        using var tracking = ModuleContexts.Tracking("Host=localhost;Database=unused");

        tracking
            .Model.GetEntityTypes()
            .Select(entity => entity.GetSchema())
            .Distinct()
            .Should()
            .Equal(TrackingDbContext.Schema);
    }

    [Fact]
    public async Task A_monolith_database_hands_its_tracking_events_over_with_their_rows()
    {
        var shipment = TestData.ShipmentWithTwoParcels();

        var connectionString = await HandedOverDatabaseAsync(shipment);

        await using var tracking = ModuleContexts.Tracking(connectionString);
        (await tracking.TrackingEvents.ToListAsync(Cancellation))
            .Should()
            .ContainSingle()
            .Which.ShipmentId.Should()
            .Be(shipment.Id);
        (await TrackingEventTablesAsync(connectionString))
            .Should()
            .Equal("tracking.tracking_events");
    }

    [Fact]
    public async Task The_service_creates_the_table_the_monolith_handed_over()
    {
        var handedOver = await HandedOverDatabaseAsync(TestData.ShipmentWithTwoParcels());

        var created = postgres.NewDatabase();
        await using (var tracking = ModuleContexts.Tracking(created))
        {
            await tracking.Database.MigrateAsync(Cancellation);
        }

        (await TrackingEventTablesAsync(created)).Should().Equal("tracking.tracking_events");
        (await DescribeTrackingEventTableAsync(created))
            .Should()
            .Equal(await DescribeTrackingEventTableAsync(handedOver));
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
                TrackingDbContext.Schema,
                Cancellation
            )
        )
            .Should()
            .BeEmpty();
        (await monolith.Shipments.SingleAsync(Cancellation)).Id.Should().Be(shipment.Id);
    }

    [Fact]
    public async Task A_new_database_of_Shipments_holds_no_tracking_events()
    {
        var connectionString = postgres.NewDatabase();
        await using var monolith = ModuleContexts.Shipments(connectionString);

        await monolith.Database.MigrateAsync(Cancellation);

        (await TrackingEventTablesAsync(connectionString)).Should().BeEmpty();
    }

    /// <summary>
    /// A database of the version before: the monolith left one event of the shipment, and the
    /// Tracking module took it over.
    /// </summary>
    private async Task<string> HandedOverDatabaseAsync(Shipment shipment)
    {
        var connectionString = postgres.NewDatabase();
        await using var monolith = ModuleContexts.Shipments(connectionString);
        await monolith.MigrateMonolithToAsync(
            MonolithMigrationOwningTrackingEvents,
            [shipment],
            Cancellation
        );
        await monolith.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO waybill.tracking_events
                (id, tracking_number, shipment_id, type, description, occurred_at)
            VALUES (gen_random_uuid(), {shipment.TrackingNumber.Value}, {shipment.Id.Value},
                'Booked', 'The shipment was booked.', {TestData.Now})
            """,
            Cancellation
        );
        await monolith.Database.MigrateAsync(LastMigrationWithTracking, Cancellation);

        await using var tracking = ModuleContexts.Tracking(connectionString);
        await tracking.Database.MigrateAsync(Cancellation);
        return connectionString;
    }

    private static Task<List<string>> TrackingEventTablesAsync(string connectionString) =>
        SchemaInspector.TablesNamedAsync(connectionString, "tracking_events", Cancellation);

    private static Task<List<string>> DescribeTrackingEventTableAsync(string connectionString) =>
        SchemaInspector.DescribeTableAsync(
            connectionString,
            TrackingDbContext.Schema,
            "tracking_events",
            Cancellation
        );
}
