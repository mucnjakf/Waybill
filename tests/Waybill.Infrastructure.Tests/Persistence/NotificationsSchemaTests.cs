using Microsoft.EntityFrameworkCore;
using Waybill.Infrastructure.Tests.Support;
using Waybill.Notifications.Infrastructure.Persistence;

namespace Waybill.Infrastructure.Tests.Persistence;

/// <summary>
/// Notifications' schema is reached two ways: a database the monolith's migrations created hands its
/// notification table over and gives up the contact details of its confirmed shipments, and a
/// database without them gets new, empty tables. Both must end with the same definitions, without
/// the foreign key to the monolith's shipments.
/// </summary>
public sealed class NotificationsSchemaTests(PostgresFixture postgres)
{
    /// <summary>The last monolith migration that still owns the notifications.</summary>
    private const string MonolithMigrationOwningNotifications =
        "20261218122007_HandOverTrackingEventsToTracking";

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
    public async Task Starting_keeps_the_notifications_in_the_notifications_schema_only()
    {
        var connectionString = postgres.NewDatabase();
        await using var system = await TestSystem.StartAsync(
            postgres,
            connectionString: connectionString
        );

        (await NotificationTablesAsync(connectionString))
            .Should()
            .Equal("notifications.notifications");
    }

    [Fact]
    public async Task A_monolith_database_hands_its_notifications_and_contacts_over()
    {
        var connectionString = postgres.NewDatabase();
        var confirmed = TestData.ShipmentWithTwoParcels();
        confirmed.Confirm(TestData.Now);
        var pending = TestData.ShipmentWithTwoParcels();
        await using (var monolith = ModuleContexts.Monolith(connectionString))
        {
            await monolith.Database.MigrateAsync(
                MonolithMigrationOwningNotifications,
                Cancellation
            );
            monolith.Shipments.AddRange(confirmed, pending);
            await monolith.SaveChangesAsync(Cancellation);
            await monolith.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO waybill.notifications
                    (id, shipment_id, channel, recipient, template, status, created_at,
                     provider_message_id, error)
                VALUES (gen_random_uuid(), {confirmed.Id.Value}, 'Email', {confirmed.Sender.Email},
                    'BookingConfirmed', 'Sent', {TestData.Now}, 'MSG-1', NULL)
                """,
                Cancellation
            );
        }

        await using var system = await TestSystem.StartAsync(
            postgres,
            connectionString: connectionString
        );

        var notifications = await system.QueryNotificationsAsync(db =>
            db.Notifications.ToListAsync(Cancellation)
        );
        notifications.Should().ContainSingle().Which.ShipmentId.Should().Be(confirmed.Id);
        var contacts = await system.QueryNotificationsAsync(db =>
            db.ShipmentContacts.ToListAsync(Cancellation)
        );
        var kept = contacts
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
    public async Task Notifications_alone_creates_the_tables_the_monolith_hands_over()
    {
        var handedOver = postgres.NewDatabase();
        await using (await TestSystem.StartAsync(postgres, connectionString: handedOver)) { }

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

    private static Task<List<string>> NotificationTablesAsync(string connectionString) =>
        SchemaInspector.TablesNamedAsync(connectionString, "notifications", Cancellation);

    private static Task<List<string>> DescribeAsync(string connectionString, string table) =>
        SchemaInspector.DescribeTableAsync(
            connectionString,
            NotificationsDbContext.Schema,
            table,
            Cancellation
        );
}
