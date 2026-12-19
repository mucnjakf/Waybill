using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using Waybill.DataGenerator.Rows;
using Waybill.Tracking.Infrastructure.Persistence;

namespace Waybill.DataGenerator.Loading;

/// <summary>The Tracking service's part of the data set: every tracking event.</summary>
internal static class SeedTrackingDatabase
{
    public const string ConnectionStringName = "tracking";

    public static async Task SeedAsync(
        string connectionString,
        DataSet dataSet,
        CancellationToken cancellationToken
    )
    {
        await using var tracking = new TrackingDbContext(
            TrackingDatabase
                .Configure(new DbContextOptionsBuilder<TrackingDbContext>(), connectionString)
                .Options
        );
        await ServiceDatabase.SeedAsync(
            tracking,
            tracking.TrackingEvents,
            connection => LoadAsync(connection, dataSet, cancellationToken),
            cancellationToken
        );
    }

    private static Task LoadAsync(
        NpgsqlConnection connection,
        DataSet dataSet,
        CancellationToken cancellationToken
    ) =>
        connection.CopyAsync(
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
}
