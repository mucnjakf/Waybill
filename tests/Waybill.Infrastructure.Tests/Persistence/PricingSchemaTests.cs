using Microsoft.EntityFrameworkCore;
using Waybill.Infrastructure.Persistence;
using Waybill.Infrastructure.Tests.Support;
using Waybill.Pricing.Infrastructure.Persistence;
using Waybill.SharedKernel;

namespace Waybill.Infrastructure.Tests.Persistence;

/// <summary>
/// Pricing's schema is reached two ways: a database the monolith's migrations created hands its
/// tariff table over, and a database without one gets a new table. Both must end in the same state.
/// </summary>
public sealed class PricingSchemaTests(PostgresFixture postgres)
{
    private const string MonolithSchemaMigration = "20261217200652_InitialSchema";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public void Each_context_maps_only_its_own_schema()
    {
        const string unused = "Host=localhost;Database=unused";
        using var pricing = ModuleContexts.Pricing(unused);
        using var monolith = ModuleContexts.Monolith(unused);

        pricing
            .Model.GetEntityTypes()
            .Select(entity => entity.GetSchema())
            .Distinct()
            .Should()
            .Equal(PricingDbContext.Schema);
        monolith
            .Model.GetEntityTypes()
            .Select(entity => entity.GetSchema())
            .Distinct()
            .Should()
            .Equal(WaybillDbContext.Schema);
    }

    [Fact]
    public async Task Starting_keeps_the_tariffs_in_the_pricing_schema_only()
    {
        var connectionString = postgres.NewDatabase();
        await using var system = await TestSystem.StartAsync(
            postgres,
            connectionString: connectionString
        );

        (await TariffTablesAsync(connectionString)).Should().Equal("pricing.tariffs");
    }

    [Fact]
    public async Task A_monolith_database_hands_its_tariffs_over_with_their_rows()
    {
        var connectionString = postgres.NewDatabase();
        await using (var monolith = ModuleContexts.Monolith(connectionString))
        {
            await monolith.Database.MigrateAsync(MonolithSchemaMigration, Cancellation);
            await monolith.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO waybill.tariffs
                    (id, service_level, zone, min_weight_kg, max_weight_kg, price_amount, price_currency)
                VALUES (1, 'Standard', 'Local', 0, 1, 9.99, 'EUR')
                """,
                Cancellation
            );
        }

        await using var system = await TestSystem.StartAsync(
            postgres,
            connectionString: connectionString
        );

        var tariffs = await system.QueryPricingAsync(db => db.Tariffs.ToListAsync(Cancellation));
        tariffs.Should().ContainSingle().Which.Price.Should().Be(Money.Eur(9.99m));
        (await TariffTablesAsync(connectionString)).Should().Equal("pricing.tariffs");
    }

    [Fact]
    public async Task Pricing_alone_creates_the_table_the_monolith_hands_over()
    {
        var handedOver = postgres.NewDatabase();
        await using (await TestSystem.StartAsync(postgres, connectionString: handedOver)) { }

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
