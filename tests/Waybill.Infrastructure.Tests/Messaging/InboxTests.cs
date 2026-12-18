using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Npgsql;
using Waybill.Infrastructure.Tests.Support;
using Waybill.Notifications.Application;
using Waybill.Shipments.Application;

namespace Waybill.Infrastructure.Tests.Messaging;

/// <summary>
/// A consumer's change and the mark that its event is handled are one transaction, so a crash leaves
/// either both or neither, and an event is never applied twice.
/// </summary>
public sealed class InboxTests(PostgresFixture postgres)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("tracking", "tracking.tracking_events")]
    [InlineData("notifications", "notifications.notifications")]
    public async Task The_change_and_the_handled_event_are_saved_in_one_transaction(
        string queue,
        string table
    )
    {
        var connectionString = postgres.NewDatabase();
        await using var system = await TestSystem.StartAsync(
            postgres,
            services =>
                services.Replace(
                    ServiceDescriptor.Scoped<INotificationProvider, FakeNotificationProvider>()
                ),
            connectionString: connectionString
        );
        var shipment = TestData.ShipmentWithTwoParcels();
        shipment.Confirm(TestData.Now);

        await system.InScopeAsync(async provider =>
        {
            provider.GetRequiredService<IShipmentRepository>().Add(shipment);
            await provider
                .GetRequiredService<IShipmentsUnitOfWork>()
                .SaveChangesAsync(CancellationToken.None);
        });

        var (status, handledIn) = await HandledEventAsync(connectionString, queue);
        status.Should().Be("Handled");
        handledIn.Should().Be(await WrittenInAsync(connectionString, table));
    }

    /// <summary>The state of the queue's only event, and the transaction that last wrote it.</summary>
    private static async Task<(string Status, string Transaction)> HandledEventAsync(
        string connectionString,
        string queue
    )
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(Cancellation);
        await using var command = new NpgsqlCommand(
            "SELECT status, xmin::text FROM wolverine.wolverine_incoming_envelopes WHERE received_at LIKE '%/' || @queue || '%'",
            connection
        );
        command.Parameters.AddWithValue("queue", queue);
        await using var reader = await command.ExecuteReaderAsync(Cancellation);
        (await reader.ReadAsync(Cancellation)).Should().BeTrue($"{queue} received the event");
        var handled = (reader.GetString(0), reader.GetString(1));
        (await reader.ReadAsync(Cancellation)).Should().BeFalse("it received no other");
        return handled;
    }

    /// <summary>The transaction that wrote the table's only row.</summary>
    private static async Task<string> WrittenInAsync(string connectionString, string table)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(Cancellation);
        await using var command = new NpgsqlCommand($"SELECT xmin::text FROM {table}", connection);
        return (string)(await command.ExecuteScalarAsync(Cancellation))!;
    }
}
