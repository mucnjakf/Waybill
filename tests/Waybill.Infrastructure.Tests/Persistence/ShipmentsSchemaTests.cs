using Microsoft.EntityFrameworkCore;
using Waybill.Infrastructure.Tests.Support;
using Waybill.Shipments.Infrastructure.Persistence;

namespace Waybill.Infrastructure.Tests.Persistence;

/// <summary>
/// Shipments keeps the monolith's migrations, so its schema is reached one way: a new database and a
/// database of any earlier version both run the migrations they lack, and the shipments move out of
/// the monolith's schema.
/// </summary>
public sealed class ShipmentsSchemaTests(PostgresFixture postgres)
{
    /// <summary>The whole of S0: the monolith's only migration before the first extraction.</summary>
    private const string MonolithSchemaMigration = "20261217200652_InitialSchema";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public void The_context_maps_only_its_own_schema()
    {
        using var shipments = ModuleContexts.Shipments("Host=localhost;Database=unused");

        shipments
            .Model.GetEntityTypes()
            .Select(entity => entity.GetSchema())
            .Distinct()
            .Should()
            .Equal(ShipmentsDbContext.Schema);
    }

    [Fact]
    public async Task Starting_leaves_only_the_migrations_history_in_the_monoliths_schema()
    {
        var connectionString = postgres.NewDatabase();
        await using var system = await TestSystem.StartAsync(
            postgres,
            connectionString: connectionString
        );

        (await ShipmentTablesAsync(connectionString)).Should().Equal("shipments.shipments");
        (
            await SchemaInspector.TablesInSchemaAsync(
                connectionString,
                ShipmentsDatabase.MigrationsHistorySchema,
                Cancellation
            )
        )
            .Should()
            .Equal("waybill.__ef_migrations_history");
    }

    [Fact]
    public async Task An_s0_database_is_upgraded_with_its_shipments()
    {
        var connectionString = postgres.NewDatabase();
        var shipment = TestData.ShipmentWithTwoParcels();
        shipment.Confirm(TestData.Now);
        await using (var monolith = ModuleContexts.Shipments(connectionString))
        {
            await monolith.MigrateMonolithToAsync(
                MonolithSchemaMigration,
                [shipment],
                Cancellation
            );
        }
        (await ShipmentTablesAsync(connectionString)).Should().Equal("waybill.shipments");

        await using var system = await TestSystem.StartAsync(
            postgres,
            connectionString: connectionString
        );

        var upgraded = await system.QueryAsync(db => db.Shipments.ToListAsync(Cancellation));
        upgraded
            .Should()
            .ContainSingle()
            .Which.Should()
            .BeEquivalentTo(shipment, options => options.Excluding(s => s.DomainEvents));
        (await system.QueryNotificationsAsync(db => db.ShipmentContacts.ToListAsync(Cancellation)))
            .Should()
            .ContainSingle("its contacts are copied from where the shipments have moved to")
            .Which.ShipmentId.Should()
            .Be(shipment.Id);
        (await ShipmentTablesAsync(connectionString)).Should().Equal("shipments.shipments");
    }

    private static Task<List<string>> ShipmentTablesAsync(string connectionString) =>
        SchemaInspector.TablesNamedAsync(connectionString, "shipments", Cancellation);
}
