using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using Waybill.DataGenerator.Rows;
using Waybill.Delivery.Infrastructure.Persistence;

namespace Waybill.DataGenerator.Loading;

/// <summary>
/// The Delivery service's part of the data set: every pickup slot, and the delivery job of every
/// shipment. A database the service has already started on holds pickup slots with random identifiers,
/// so it is refused.
/// </summary>
internal static class SeedDeliveryDatabase
{
    public const string ConnectionStringName = "delivery";

    private static readonly JsonSerializerOptions Json = new();

    public static async Task SeedAsync(
        string connectionString,
        DataSet dataSet,
        CancellationToken cancellationToken
    )
    {
        await using var delivery = new DeliveryDbContext(
            DeliveryDatabase
                .Configure(new DbContextOptionsBuilder<DeliveryDbContext>(), connectionString)
                .Options
        );
        await ServiceDatabase.SeedAsync(
            delivery,
            delivery.PickupSlots,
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
        await connection.CopyAsync(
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
    }
}
