using Microsoft.EntityFrameworkCore;
using Waybill.Infrastructure.Tests.Support;
using Waybill.Notifications.Infrastructure.Persistence;
using Waybill.Shipments.Domain;

namespace Waybill.Infrastructure.Tests.Persistence;

/// <summary>
/// Notifications' schema is reached two ways: up to S1 the monolith handed its notification table over
/// and gave up the contact details of its confirmed shipments, and the service creates new, empty
/// tables in its own database. Both must end with the same definitions, without the foreign key to
/// the monolith's shipments. The monolith then drops its copy.
/// </summary>
public sealed class NotificationsSchemaTests(PostgresFixture postgres)
{
    /// <summary>The last monolith migration that still owns the notifications.</summary>
    private const string MonolithMigrationOwningNotifications =
        "20261218122007_HandOverTrackingEventsToTracking";

    /// <summary>The last migration before Notifications became a service: the monolith as of S1.</summary>
    private const string LastMigrationWithNotifications = "20261218225859_AddBookingSagas";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public void The_context_maps_only_its_own_schema()
    {
        using var notifications = ModuleContexts.Notifications("Host=localhost;Database=unused");

        notifications
            .Model.GetEntityTypes()
            .Select(entity => entity.GetSchema())
            .Distinct()
            .Should()
            .Equal(NotificationsDbContext.Schema);
    }

    [Fact]
    public async Task A_monolith_database_hands_its_notifications_and_contacts_over()
    {
        var confirmed = TestData.ShipmentWithTwoParcels();
        confirmed.Confirm(TestData.Now);
        var pending = TestData.ShipmentWithTwoParcels();

        var connectionString = await HandedOverDatabaseAsync(confirmed, pending);

        await using var notifications = ModuleContexts.Notifications(connectionString);
        (await notifications.Notifications.ToListAsync(Cancellation))
            .Should()
            .ContainSingle()
            .Which.ShipmentId.Should()
            .Be(confirmed.Id);
        var kept = (await notifications.ShipmentContacts.ToListAsync(Cancellation))
            .Should()
            .ContainSingle("a pending shipment was never confirmed")
            .Subject;
        kept.ShipmentId.Should().Be(confirmed.Id);
        kept.SenderEmail.Should().Be(confirmed.Sender.Email);
        kept.RecipientEmail.Should().Be(confirmed.Recipient.Email);
        kept.RecipientPhone.Should().Be(confirmed.Recipient.Phone);
        (await NotificationTablesAsync(connectionString))
            .Should()
            .Equal("notifications.notifications");
    }

    [Fact]
    public async Task The_service_creates_the_tables_the_monolith_handed_over()
    {
        var confirmed = TestData.ShipmentWithTwoParcels();
        confirmed.Confirm(TestData.Now);
        var handedOver = await HandedOverDatabaseAsync(confirmed);

        var created = postgres.NewDatabase();
        await using (var notifications = ModuleContexts.Notifications(created))
        {
            await notifications.Database.MigrateAsync(Cancellation);
        }

        (await NotificationTablesAsync(created)).Should().Equal("notifications.notifications");
        foreach (var table in new[] { "notifications", "shipment_contacts" })
        {
            (await DescribeAsync(created, table))
                .Should()
                .Equal(await DescribeAsync(handedOver, table), "the {0} table", table);
        }
    }

    [Fact]
    public async Task The_monolith_drops_its_copy_and_keeps_its_shipments()
    {
        var confirmed = TestData.ShipmentWithTwoParcels();
        confirmed.Confirm(TestData.Now);
        var connectionString = await HandedOverDatabaseAsync(confirmed);

        await using var monolith = ModuleContexts.Shipments(connectionString);
        await monolith.Database.MigrateAsync(Cancellation);

        (await TablesOfNotificationsAsync(connectionString)).Should().BeEmpty();
        (await monolith.Shipments.SingleAsync(Cancellation)).Id.Should().Be(confirmed.Id);
    }

    [Fact]
    public async Task A_new_database_of_Shipments_holds_no_notifications()
    {
        var connectionString = postgres.NewDatabase();
        await using var monolith = ModuleContexts.Shipments(connectionString);

        await monolith.Database.MigrateAsync(Cancellation);

        (await NotificationTablesAsync(connectionString)).Should().BeEmpty();
    }

    /// <summary>
    /// An S1 database: the monolith left one notification, of the first shipment, and the
    /// Notifications module took it over.
    /// </summary>
    private async Task<string> HandedOverDatabaseAsync(params Shipment[] shipments)
    {
        var connectionString = postgres.NewDatabase();
        await using var monolith = ModuleContexts.Shipments(connectionString);
        await monolith.MigrateMonolithToAsync(
            MonolithMigrationOwningNotifications,
            shipments,
            Cancellation
        );
        await monolith.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO waybill.notifications
                (id, shipment_id, channel, recipient, template, status, created_at,
                 provider_message_id, error)
            VALUES (gen_random_uuid(), {shipments[0].Id.Value}, 'Email', {shipments[
                0
            ].Sender.Email},
                'BookingConfirmed', 'Sent', {TestData.Now}, 'MSG-1', NULL)
            """,
            Cancellation
        );
        await monolith.Database.MigrateAsync(LastMigrationWithNotifications, Cancellation);

        await using var notifications = ModuleContexts.Notifications(connectionString);
        await notifications.Database.MigrateAsync(Cancellation);
        return connectionString;
    }

    private static Task<List<string>> NotificationTablesAsync(string connectionString) =>
        SchemaInspector.TablesNamedAsync(connectionString, "notifications", Cancellation);

    private static Task<List<string>> TablesOfNotificationsAsync(string connectionString) =>
        SchemaInspector.TablesInSchemaAsync(
            connectionString,
            NotificationsDbContext.Schema,
            Cancellation
        );

    private static Task<List<string>> DescribeAsync(string connectionString, string table) =>
        SchemaInspector.DescribeTableAsync(
            connectionString,
            NotificationsDbContext.Schema,
            table,
            Cancellation
        );
}
