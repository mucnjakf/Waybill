using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;
using Waybill.Billing.Infrastructure.Persistence;
using Waybill.DataGenerator.Rows;

namespace Waybill.DataGenerator.Loading;

/// <summary>The Billing service's part of the data set: the payment of every shipment.</summary>
internal static class SeedBillingDatabase
{
    public const string ConnectionStringName = "billing";

    public static async Task SeedAsync(
        string connectionString,
        DataSet dataSet,
        CancellationToken cancellationToken
    )
    {
        await using var billing = new BillingDbContext(
            BillingDatabase
                .Configure(new DbContextOptionsBuilder<BillingDbContext>(), connectionString)
                .Options
        );
        await ServiceDatabase.SeedAsync(
            billing,
            billing.Payments,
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
}
