using Microsoft.EntityFrameworkCore;
using Waybill.Infrastructure.Tests.Support;
using Waybill.Pricing.Infrastructure.Persistence;
using Waybill.SharedKernel;

namespace Waybill.Infrastructure.Tests.Persistence;

/// <summary>
/// Pricing's schema is reached two ways: up to S1 the monolith handed its tariff table over, and the
/// service creates a new table in its own database. Both must end in the same state. The monolith then
/// drops its copy.
/// </summary>
public sealed class PricingSchemaTests(PostgresFixture postgres)
{
    /// <summary>The last monolith migration that still owns the tariffs.</summary>
    private const string MonolithMigrationOwningTariffs = "20261217200652_InitialSchema";

    /// <summary>The last migration before Pricing became a service.</summary>
    private const string LastMigrationWithPricing = "20261219135856_DropTrackingEvents";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public void The_context_maps_only_its_own_schema()
    {
        using var pricing = ModuleContexts.Pricing("Host=localhost;Database=unused");

        pricing
            .Model.GetEntityTypes()
            .Select(entity => entity.GetSchema())
            .Distinct()
            .Should()
            .Equal(PricingDbContext.Schema);
    }

    [Fact]
    public async Task A_monolith_database_hands_its_tariffs_over_with_their_rows()
    {
        var connectionString = await HandedOverDatabaseAsync();

        await using var pricing = ModuleContexts.Pricing(connectionString);
        (await pricing.Tariffs.ToListAsync(Cancellation))
            .Should()
            .ContainSingle()
            .Which.Price.Should()
            .Be(Money.Eur(9.99m));
        (await TariffTablesAsync(connectionString)).Should().Equal("pricing.tariffs");
    }

    [Fact]
    public async Task The_service_creates_the_table_the_monolith_handed_over()
    {
        var handedOver = await HandedOverDatabaseAsync();

        var created = postgres.NewDatabase();
        await using (var pricing = ModuleContexts.Pricing(created))
        {
            await pricing.Database.MigrateAsync(Cancellation);
        }

        (await TariffTablesAsync(created)).Should().Equal("pricing.tariffs");
        (await DescribeTariffTableAsync(created))
            .Should()
            .Equal(await DescribeTariffTableAsync(handedOver));
    }

    [Fact]
    public async Task The_monolith_drops_its_copy()
    {
        var connectionString = await HandedOverDatabaseAsync();

        await using var monolith = ModuleContexts.Shipments(connectionString);
        await monolith.Database.MigrateAsync(Cancellation);

        (
            await SchemaInspector.TablesInSchemaAsync(
                connectionString,
                PricingDbContext.Schema,
                Cancellation
            )
        )
            .Should()
            .BeEmpty();
    }

    [Fact]
    public async Task A_new_database_of_Shipments_holds_no_tariffs()
    {
        var connectionString = postgres.NewDatabase();
        await using var monolith = ModuleContexts.Shipments(connectionString);

        await monolith.Database.MigrateAsync(Cancellation);

        (await TariffTablesAsync(connectionString)).Should().BeEmpty();
    }

    /// <summary>
    /// A database of the version before: the monolith left one tariff, and the Pricing module took it
    /// over.
    /// </summary>
    private async Task<string> HandedOverDatabaseAsync()
    {
        var connectionString = postgres.NewDatabase();
        await using var monolith = ModuleContexts.Shipments(connectionString);
        await monolith.Database.MigrateAsync(MonolithMigrationOwningTariffs, Cancellation);
        await monolith.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO waybill.tariffs
                (id, service_level, zone, min_weight_kg, max_weight_kg, price_amount, price_currency)
            VALUES (1, 'Standard', 'Local', 0, 1, 9.99, 'EUR')
            """,
            Cancellation
        );
        await monolith.Database.MigrateAsync(LastMigrationWithPricing, Cancellation);

        await using var pricing = ModuleContexts.Pricing(connectionString);
        await pricing.Database.MigrateAsync(Cancellation);
        return connectionString;
    }

    private static Task<List<string>> TariffTablesAsync(string connectionString) =>
        SchemaInspector.TablesNamedAsync(connectionString, "tariffs", Cancellation);

    private static Task<List<string>> DescribeTariffTableAsync(string connectionString) =>
        SchemaInspector.DescribeTableAsync(
            connectionString,
            PricingDbContext.Schema,
            "tariffs",
            Cancellation
        );
}
