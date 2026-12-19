using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using Waybill.DataGenerator.Rows;
using Waybill.Shipments.Infrastructure.Persistence;

namespace Waybill.DataGenerator.Loading;

/// <summary>
/// The Shipments service's part of the data set: the shipments. The columns and value formats are those
/// EF Core writes: enumerations by name, money as amount and currency, parcels as JSON with the
/// property names of the domain type.
/// </summary>
internal static class SeedShipmentsDatabase
{
    public const string ConnectionStringName = "shipments";

    private static readonly JsonSerializerOptions Json = new();

    public static async Task SeedAsync(
        string connectionString,
        DataSet dataSet,
        CancellationToken cancellationToken
    )
    {
        await using var shipments = new ShipmentsDbContext(
            ShipmentsDatabase
                .Configure(new DbContextOptionsBuilder<ShipmentsDbContext>(), connectionString)
                .Options
        );
        await ServiceDatabase.SeedAsync(
            shipments,
            shipments.Shipments,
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
    }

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
}
