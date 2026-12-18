using Microsoft.EntityFrameworkCore;
using Waybill.Billing.Domain;
using Waybill.Billing.Infrastructure.Persistence;
using Waybill.Infrastructure.Tests.Support;

namespace Waybill.Infrastructure.Tests.Persistence;

/// <summary>
/// Billing's schema is reached two ways: a database the monolith's migrations created hands its
/// payment table over, and a database without one gets a new table. Both must end in the same state,
/// without the foreign key to the monolith's shipments.
/// </summary>
public sealed class BillingSchemaTests(PostgresFixture postgres)
{
    /// <summary>The last monolith migration that still owns the payments.</summary>
    private const string MonolithMigrationOwningPayments =
        "20261218125329_HandOverNotificationsToNotifications";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public void The_context_maps_only_its_own_schema()
    {
        using var billing = ModuleContexts.Billing("Host=localhost;Database=unused");

        billing
            .Model.GetEntityTypes()
            .Select(entity => entity.GetSchema())
            .Distinct()
            .Should()
            .Equal(BillingDbContext.Schema);
    }

    [Fact]
    public async Task Starting_keeps_the_payments_in_the_billing_schema_only()
    {
        var connectionString = postgres.NewDatabase();
        await using var system = await TestSystem.StartAsync(
            postgres,
            connectionString: connectionString
        );

        (await PaymentTablesAsync(connectionString)).Should().Equal("billing.payments");
    }

    [Fact]
    public async Task A_monolith_database_hands_its_payments_over_with_their_rows()
    {
        var connectionString = postgres.NewDatabase();
        var shipment = TestData.ShipmentWithTwoParcels();
        await using (var monolith = ModuleContexts.Monolith(connectionString))
        {
            await monolith.Database.MigrateAsync(MonolithMigrationOwningPayments, Cancellation);
            monolith.Shipments.Add(shipment);
            await monolith.SaveChangesAsync(Cancellation);
            await monolith.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO waybill.payments
                    (id, shipment_id, created_at, status, provider_reference, decline_reason,
                     captured_at, voided_at, amount, currency)
                VALUES (gen_random_uuid(), {shipment.Id.Value}, {TestData.Now}, 'Authorized',
                    'AUTH-1', NULL, NULL, NULL, 12.34, 'EUR')
                """,
                Cancellation
            );
        }

        await using var system = await TestSystem.StartAsync(
            postgres,
            connectionString: connectionString
        );

        var payment = (await system.QueryBillingAsync(db => db.Payments.ToListAsync(Cancellation)))
            .Should()
            .ContainSingle()
            .Subject;
        payment.ShipmentId.Should().Be(shipment.Id);
        payment.Status.Should().Be(PaymentStatus.Authorized);
        (await PaymentTablesAsync(connectionString)).Should().Equal("billing.payments");
    }

    [Fact]
    public async Task Billing_alone_creates_the_table_the_monolith_hands_over()
    {
        var handedOver = postgres.NewDatabase();
        await using (await TestSystem.StartAsync(postgres, connectionString: handedOver)) { }

        var created = postgres.NewDatabase();
        await using (var billing = ModuleContexts.Billing(created))
        {
            await billing.Database.MigrateAsync(Cancellation);
        }

        (await PaymentTablesAsync(created)).Should().Equal("billing.payments");
        (await DescribePaymentTableAsync(created))
            .Should()
            .Equal(await DescribePaymentTableAsync(handedOver));
    }

    private static Task<List<string>> PaymentTablesAsync(string connectionString) =>
        SchemaInspector.TablesNamedAsync(connectionString, "payments", Cancellation);

    private static Task<List<string>> DescribePaymentTableAsync(string connectionString) =>
        SchemaInspector.DescribeTableAsync(
            connectionString,
            BillingDbContext.Schema,
            "payments",
            Cancellation
        );
}
