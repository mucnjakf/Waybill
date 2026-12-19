using Microsoft.EntityFrameworkCore;
using Npgsql;
using Waybill.Billing.Infrastructure.Persistence;
using Waybill.DataGenerator.Rows;
using Waybill.Delivery.Infrastructure.Persistence;
using Waybill.Shipments.Infrastructure.Persistence;

namespace Waybill.DataGenerator.Loading;

/// <summary>
/// Creates the seed state of the monolith's database: every schema, migrated in the order the
/// application migrates them, and its part of the generated data set, in one transaction, then fresh
/// planner statistics.
/// </summary>
internal static class SeedDatabase
{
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
        await shipments.Database.MigrateAsync(cancellationToken);
        await using (
            var billing = new BillingDbContext(
                BillingDatabase
                    .Configure(new DbContextOptionsBuilder<BillingDbContext>(), connectionString)
                    .Options
            )
        )
        {
            await billing.Database.MigrateAsync(cancellationToken);
        }

        await using var delivery = new DeliveryDbContext(
            DeliveryDatabase
                .Configure(new DbContextOptionsBuilder<DeliveryDbContext>(), connectionString)
                .Options
        );
        await delivery.Database.MigrateAsync(cancellationToken);

        await EnsureEmptyAsync(shipments, delivery, cancellationToken);

        await using (
            var transaction = await shipments.Database.BeginTransactionAsync(cancellationToken)
        )
        {
            var connection = (NpgsqlConnection)shipments.Database.GetDbConnection();
            await DataSetLoader.LoadAsync(connection, dataSet, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        await shipments.Database.ExecuteSqlRawAsync("VACUUM (ANALYZE)", cancellationToken);
    }

    /// <summary>
    /// The seed state is defined from an empty database. A database the application has already
    /// started on holds pickup slots with random identifiers, so it is refused too.
    /// </summary>
    private static async Task EnsureEmptyAsync(
        ShipmentsDbContext shipments,
        DeliveryDbContext delivery,
        CancellationToken cancellationToken
    )
    {
        if (
            await delivery.PickupSlots.AnyAsync(cancellationToken)
            || await shipments.Shipments.AnyAsync(cancellationToken)
        )
        {
            throw new InvalidOperationException(
                "The database already holds data. Seed a newly created database, before the application starts on it."
            );
        }
    }
}
