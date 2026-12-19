using Microsoft.EntityFrameworkCore;
using Waybill.Billing.Domain;
using Waybill.Billing.Infrastructure.Persistence;
using Waybill.Infrastructure.Tests.Support;
using Waybill.Shipments.Domain;

namespace Waybill.Infrastructure.Tests.Persistence;

/// <summary>
/// Billing's schema is reached two ways: up to S1 the monolith handed its payment table over, and the
/// service creates a new table in its own database. Both must end in the same state, without the
/// foreign key to the monolith's shipments. The monolith then drops its copy.
/// </summary>
public sealed class BillingSchemaTests(PostgresFixture postgres)
{
    /// <summary>The last monolith migration that still owns the payments.</summary>
    private const string MonolithMigrationOwningPayments =
        "20261218125329_HandOverNotificationsToNotifications";

    /// <summary>The last migration before Billing became a service.</summary>
    private const string LastMigrationWithBilling = "20261219142822_DropTariffs";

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
    public async Task A_monolith_database_hands_its_payments_over_with_their_rows()
    {
        var shipment = TestData.ShipmentWithTwoParcels();

        var connectionString = await HandedOverDatabaseAsync(shipment);

        await using var billing = ModuleContexts.Billing(connectionString);
        var payment = (await billing.Payments.ToListAsync(Cancellation))
            .Should()
            .ContainSingle()
            .Subject;
        payment.ShipmentId.Should().Be(shipment.Id);
        payment.Status.Should().Be(PaymentStatus.Authorized);
        (await PaymentTablesAsync(connectionString)).Should().Equal("billing.payments");
    }

    [Fact]
    public async Task The_service_creates_the_table_the_monolith_handed_over()
    {
        var handedOver = await HandedOverDatabaseAsync(TestData.ShipmentWithTwoParcels());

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
                BillingDbContext.Schema,
                Cancellation
            )
        )
            .Should()
            .BeEmpty();
        (await monolith.Shipments.SingleAsync(Cancellation)).Id.Should().Be(shipment.Id);
    }

    [Fact]
    public async Task A_new_database_of_Shipments_holds_no_payments()
    {
        var connectionString = postgres.NewDatabase();
        await using var monolith = ModuleContexts.Shipments(connectionString);

        await monolith.Database.MigrateAsync(Cancellation);

        (await PaymentTablesAsync(connectionString)).Should().BeEmpty();
    }

    /// <summary>
    /// A database of the version before: the monolith left the payment of the shipment, and the
    /// Billing module took it over.
    /// </summary>
    private async Task<string> HandedOverDatabaseAsync(Shipment shipment)
    {
        var connectionString = postgres.NewDatabase();
        await using var monolith = ModuleContexts.Shipments(connectionString);
        await monolith.MigrateMonolithToAsync(
            MonolithMigrationOwningPayments,
            [shipment],
            Cancellation
        );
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
        await monolith.Database.MigrateAsync(LastMigrationWithBilling, Cancellation);

        await using var billing = ModuleContexts.Billing(connectionString);
        await billing.Database.MigrateAsync(Cancellation);
        return connectionString;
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
