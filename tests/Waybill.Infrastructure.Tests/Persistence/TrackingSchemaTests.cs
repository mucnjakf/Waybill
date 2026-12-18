using Microsoft.EntityFrameworkCore;
using Waybill.Infrastructure.Tests.Support;
using Waybill.Tracking.Infrastructure.Persistence;

namespace Waybill.Infrastructure.Tests.Persistence;

/// <summary>
/// Tracking's schema is reached two ways: a database the monolith's migrations created hands its
/// tracking events over, and a database without them gets a new table. Both must end in the same
/// state, without the foreign key to the monolith's shipments.
/// </summary>
public sealed class TrackingSchemaTests(PostgresFixture postgres)
{
    /// <summary>The last monolith migration that still owns the tracking events.</summary>
    private const string MonolithMigrationOwningTrackingEvents =
        "20261218114232_HandOverTariffsToPricing";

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
    public async Task Starting_keeps_the_tracking_events_in_the_tracking_schema_only()
    {
        var connectionString = postgres.NewDatabase();
        await using var system = await TestSystem.StartAsync(
            postgres,
            connectionString: connectionString
        );

        (await TrackingEventTablesAsync(connectionString))
            .Should()
            .Equal("tracking.tracking_events");
    }

    [Fact]
    public async Task A_monolith_database_hands_its_tracking_events_over_with_their_rows()
    {
        var connectionString = postgres.NewDatabase();
        var shipment = TestData.ShipmentWithTwoParcels();
        await using (var monolith = ModuleContexts.Monolith(connectionString))
        {
            await monolith.Database.MigrateAsync(
                MonolithMigrationOwningTrackingEvents,
                Cancellation
            );
            monolith.Shipments.Add(shipment);
            await monolith.SaveChangesAsync(Cancellation);
            await monolith.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO waybill.tracking_events
                    (id, tracking_number, shipment_id, type, description, occurred_at)
                VALUES (gen_random_uuid(), {shipment.TrackingNumber.Value}, {shipment.Id.Value},
                    'Booked', 'The shipment was booked.', {TestData.Now})
                """,
                Cancellation
            );
        }

        await using var system = await TestSystem.StartAsync(
            postgres,
            connectionString: connectionString
        );

        var trackingEvents = await system.QueryTrackingAsync(db =>
            db.TrackingEvents.ToListAsync(Cancellation)
        );
        trackingEvents.Should().ContainSingle().Which.ShipmentId.Should().Be(shipment.Id);
        (await TrackingEventTablesAsync(connectionString))
            .Should()
            .Equal("tracking.tracking_events");
    }

    [Fact]
    public async Task Tracking_alone_creates_the_table_the_monolith_hands_over()
    {
        var handedOver = postgres.NewDatabase();
        await using (await TestSystem.StartAsync(postgres, connectionString: handedOver)) { }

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
