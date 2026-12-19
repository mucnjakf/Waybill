using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using Waybill.DataGenerator.Rows;
using Waybill.Notifications.Infrastructure.Persistence;
using Waybill.Shipments.Domain;

namespace Waybill.DataGenerator.Loading;

/// <summary>
/// The Notifications service's part of the data set: every notification, and the contact details of
/// the confirmed shipments.
/// </summary>
internal static class SeedNotificationsDatabase
{
    public const string ConnectionStringName = "notifications";

    public static async Task SeedAsync(
        string connectionString,
        DataSet dataSet,
        CancellationToken cancellationToken
    )
    {
        await using var notifications = new NotificationsDbContext(
            NotificationsDatabase
                .Configure(new DbContextOptionsBuilder<NotificationsDbContext>(), connectionString)
                .Options
        );
        await ServiceDatabase.SeedAsync(
            notifications,
            notifications.Notifications,
            connection => LoadAsync(connection, dataSet, cancellationToken),
            cancellationToken
        );
    }

    private static async Task LoadAsync(
        NpgsqlConnection connection,
        DataSet dataSet,
        CancellationToken cancellationToken
    )
    {
        await connection.CopyAsync(
            NotificationsDbContext.Schema,
            """
            notifications (id, shipment_id, channel, recipient, template, status, created_at,
                provider_message_id, error)
            """,
            dataSet.Notifications,
            async (row, notification, token) =>
            {
                await row.WriteAsync(notification.Id, NpgsqlDbType.Uuid, token);
                await row.WriteAsync(notification.ShipmentId, NpgsqlDbType.Uuid, token);
                await row.WriteAsync(notification.Channel.ToString(), NpgsqlDbType.Text, token);
                await row.WriteAsync(notification.Recipient, NpgsqlDbType.Text, token);
                await row.WriteAsync(notification.Template.ToString(), NpgsqlDbType.Text, token);
                await row.WriteAsync(notification.Status.ToString(), NpgsqlDbType.Text, token);
                await row.WriteAsync(notification.CreatedAt, NpgsqlDbType.TimestampTz, token);
                await row.WriteAsync(notification.ProviderMessageId, NpgsqlDbType.Text, token);
                await row.WriteNullAsync(token);
            },
            cancellationToken
        );
        await connection.CopyAsync(
            NotificationsDbContext.Schema,
            "shipment_contacts (shipment_id, sender_email, recipient_email, recipient_phone)",
            dataSet.Shipments.Where(WasConfirmed),
            async (row, shipment, token) =>
            {
                await row.WriteAsync(shipment.Id, NpgsqlDbType.Uuid, token);
                await row.WriteAsync(shipment.Sender.Email, NpgsqlDbType.Text, token);
                await row.WriteAsync(shipment.Recipient.Email, NpgsqlDbType.Text, token);
                await row.WriteAsync(shipment.Recipient.Phone, NpgsqlDbType.Text, token);
            },
            cancellationToken
        );
    }

    /// <summary>
    /// Notifications keeps the contact details of every shipment it was told was confirmed: all but
    /// the pending and the rejected ones.
    /// </summary>
    private static bool WasConfirmed(ShipmentRow shipment) =>
        shipment.Status is not (ShipmentStatus.Pending or ShipmentStatus.Rejected);
}
