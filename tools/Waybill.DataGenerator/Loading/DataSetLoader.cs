using System.Text.Json;
using Npgsql;
using NpgsqlTypes;
using Waybill.Billing.Infrastructure.Persistence;
using Waybill.DataGenerator.Rows;
using Waybill.Delivery.Infrastructure.Persistence;
using Waybill.Notifications.Infrastructure.Persistence;
using Waybill.Shipments.Domain;
using Waybill.Shipments.Infrastructure.Persistence;
using Waybill.Tracking.Infrastructure.Persistence;

namespace Waybill.DataGenerator.Loading;

/// <summary>
/// Copies the data set into its schemas with PostgreSQL's binary <c>COPY</c>. The columns and
/// value formats are those EF Core writes: enumerations by name, money as amount and currency, parcels
/// and attempts as JSON with the property names of the domain types.
/// </summary>
internal static class DataSetLoader
{
    private static readonly JsonSerializerOptions Json = new();

    public static async Task LoadAsync(
        NpgsqlConnection connection,
        DataSet dataSet,
        CancellationToken cancellationToken
    )
    {
        await CopyAsync(
            connection,
            DeliveryDbContext.Schema,
            "pickup_slots (id, area, date, window_start, window_end, capacity, reserved)",
            dataSet.PickupSlots,
            async (row, slot, token) =>
            {
                await row.WriteAsync(slot.Id, NpgsqlDbType.Uuid, token);
                await row.WriteAsync(slot.Area, NpgsqlDbType.Integer, token);
                await row.WriteAsync(slot.Date, NpgsqlDbType.Date, token);
                await row.WriteAsync(slot.WindowStart, NpgsqlDbType.Time, token);
                await row.WriteAsync(slot.WindowEnd, NpgsqlDbType.Time, token);
                await row.WriteAsync(slot.Capacity, NpgsqlDbType.Integer, token);
                await row.WriteAsync(slot.Reserved, NpgsqlDbType.Integer, token);
            },
            cancellationToken
        );
        await CopyAsync(
            connection,
            ShipmentsDbContext.Schema,
            """
            shipments (id, tracking_number, service_level, created_at, status, rejection_reason,
                confirmed_at, rejected_at, cancelled_at, picked_up_at, delivered_at, price_amount,
                price_currency, recipient_email, recipient_name, recipient_phone, recipient_address_city,
                recipient_address_country, recipient_address_postal_code, recipient_address_street,
                sender_email, sender_name, sender_phone, sender_address_city, sender_address_country,
                sender_address_postal_code, sender_address_street, parcels)
            """,
            dataSet.Shipments,
            async (row, shipment, token) =>
            {
                await row.WriteAsync(shipment.Id, NpgsqlDbType.Uuid, token);
                await row.WriteAsync(shipment.TrackingNumber, NpgsqlDbType.Text, token);
                await row.WriteAsync(shipment.ServiceLevel.ToString(), NpgsqlDbType.Text, token);
                await row.WriteAsync(shipment.CreatedAt, NpgsqlDbType.TimestampTz, token);
                await row.WriteAsync(shipment.Status.ToString(), NpgsqlDbType.Text, token);
                await row.WriteNullAsync(token);
                await row.WriteAsync(shipment.ConfirmedAt, NpgsqlDbType.TimestampTz, token);
                await row.WriteNullAsync(token);
                await row.WriteNullableAsync(shipment.CancelledAt, NpgsqlDbType.TimestampTz, token);
                await row.WriteNullableAsync(shipment.PickedUpAt, NpgsqlDbType.TimestampTz, token);
                await row.WriteNullableAsync(shipment.DeliveredAt, NpgsqlDbType.TimestampTz, token);
                await row.WriteAsync(shipment.Price.Amount, NpgsqlDbType.Numeric, token);
                await row.WriteAsync(shipment.Price.Currency.ToString(), NpgsqlDbType.Text, token);
                await WritePartyAsync(row, shipment.Recipient, token);
                await WritePartyAsync(row, shipment.Sender, token);
                await row.WriteAsync(
                    JsonSerializer.Serialize(shipment.Parcels, Json),
                    NpgsqlDbType.Jsonb,
                    token
                );
            },
            cancellationToken
        );
        await CopyAsync(
            connection,
            BillingDbContext.Schema,
            """
            payments (id, shipment_id, created_at, status, provider_reference, decline_reason,
                captured_at, voided_at, amount, currency)
            """,
            dataSet.Payments,
            async (row, payment, token) =>
            {
                await row.WriteAsync(payment.Id, NpgsqlDbType.Uuid, token);
                await row.WriteAsync(payment.ShipmentId, NpgsqlDbType.Uuid, token);
                await row.WriteAsync(payment.CreatedAt, NpgsqlDbType.TimestampTz, token);
                await row.WriteAsync(payment.Status.ToString(), NpgsqlDbType.Text, token);
                await row.WriteAsync(payment.ProviderReference, NpgsqlDbType.Text, token);
                await row.WriteNullAsync(token);
                await row.WriteNullableAsync(payment.CapturedAt, NpgsqlDbType.TimestampTz, token);
                await row.WriteNullableAsync(payment.VoidedAt, NpgsqlDbType.TimestampTz, token);
                await row.WriteAsync(payment.Amount.Amount, NpgsqlDbType.Numeric, token);
                await row.WriteAsync(payment.Amount.Currency.ToString(), NpgsqlDbType.Text, token);
            },
            cancellationToken
        );
        await CopyAsync(
            connection,
            DeliveryDbContext.Schema,
            """
            delivery_jobs (id, shipment_id, tracking_number, area, pickup_slot_id, assigned_courier,
                created_at, status, picked_up_by, picked_up_at, delivered_at, attempts)
            """,
            dataSet.DeliveryJobs,
            async (row, job, token) =>
            {
                await row.WriteAsync(job.Id, NpgsqlDbType.Uuid, token);
                await row.WriteAsync(job.ShipmentId, NpgsqlDbType.Uuid, token);
                await row.WriteAsync(job.TrackingNumber, NpgsqlDbType.Text, token);
                await row.WriteAsync(job.Area, NpgsqlDbType.Integer, token);
                await row.WriteAsync(job.PickupSlotId, NpgsqlDbType.Uuid, token);
                await row.WriteAsync(job.AssignedCourier, NpgsqlDbType.Text, token);
                await row.WriteAsync(job.CreatedAt, NpgsqlDbType.TimestampTz, token);
                await row.WriteAsync(job.Status.ToString(), NpgsqlDbType.Text, token);
                await row.WriteNullableAsync(job.PickedUpBy, NpgsqlDbType.Text, token);
                await row.WriteNullableAsync(job.PickedUpAt, NpgsqlDbType.TimestampTz, token);
                await row.WriteNullableAsync(job.DeliveredAt, NpgsqlDbType.TimestampTz, token);
                await row.WriteAsync(
                    JsonSerializer.Serialize(job.Attempts, Json),
                    NpgsqlDbType.Jsonb,
                    token
                );
            },
            cancellationToken
        );
        await CopyAsync(
            connection,
            TrackingDbContext.Schema,
            "tracking_events (id, tracking_number, shipment_id, type, description, occurred_at)",
            dataSet.TrackingEvents,
            async (row, trackingEvent, token) =>
            {
                await row.WriteAsync(trackingEvent.Id, NpgsqlDbType.Uuid, token);
                await row.WriteAsync(trackingEvent.TrackingNumber, NpgsqlDbType.Text, token);
                await row.WriteAsync(trackingEvent.ShipmentId, NpgsqlDbType.Uuid, token);
                await row.WriteAsync(trackingEvent.Type.ToString(), NpgsqlDbType.Text, token);
                await row.WriteAsync(trackingEvent.Description, NpgsqlDbType.Text, token);
                await row.WriteAsync(trackingEvent.OccurredAt, NpgsqlDbType.TimestampTz, token);
            },
            cancellationToken
        );
        await CopyAsync(
            connection,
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
        await CopyAsync(
            connection,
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

    private static async Task WritePartyAsync(
        NpgsqlBinaryImporter row,
        PartyRow party,
        CancellationToken cancellationToken
    )
    {
        await row.WriteAsync(party.Email, NpgsqlDbType.Text, cancellationToken);
        await row.WriteAsync(party.Name, NpgsqlDbType.Text, cancellationToken);
        await row.WriteAsync(party.Phone, NpgsqlDbType.Text, cancellationToken);
        await row.WriteAsync(party.Address.City, NpgsqlDbType.Text, cancellationToken);
        await row.WriteAsync(party.Address.Country, NpgsqlDbType.Text, cancellationToken);
        await row.WriteAsync(party.Address.PostalCode, NpgsqlDbType.Text, cancellationToken);
        await row.WriteAsync(party.Address.Street, NpgsqlDbType.Text, cancellationToken);
    }

    private static async Task CopyAsync<T>(
        NpgsqlConnection connection,
        string schema,
        string tableAndColumns,
        IEnumerable<T> items,
        Func<NpgsqlBinaryImporter, T, CancellationToken, Task> writeRow,
        CancellationToken cancellationToken
    )
    {
        await using var importer = await connection.BeginBinaryImportAsync(
            $"COPY {schema}.{tableAndColumns} FROM STDIN (FORMAT BINARY)",
            cancellationToken
        );
        foreach (var item in items)
        {
            await importer.StartRowAsync(cancellationToken);
            await writeRow(importer, item, cancellationToken);
        }

        await importer.CompleteAsync(cancellationToken);
    }
}
