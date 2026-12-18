using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using Waybill.Billing.Infrastructure.Persistence;
using Waybill.DataGenerator.Rows;
using Waybill.Delivery.Infrastructure.Persistence;
using Waybill.Infrastructure.Persistence;
using Waybill.Notifications.Infrastructure.Persistence;
using Waybill.Pricing.Domain;
using Waybill.Pricing.Infrastructure.Persistence;
using Waybill.Tracking.Infrastructure.Persistence;

namespace Waybill.DataGenerator.Loading;

/// <summary>
/// Creates the seed state of a database: every schema, migrated in the order the application migrates
/// them, the tariff table, and the generated data set, all in one transaction, then fresh planner
/// statistics.
/// </summary>
internal static class SeedDatabase
{
    public static async Task SeedAsync(
        string connectionString,
        DataSet dataSet,
        CancellationToken cancellationToken
    )
    {
        await using var dbContext = new WaybillDbContext(
            WaybillDatabase
                .Configure(new DbContextOptionsBuilder<WaybillDbContext>(), connectionString)
                .Options
        );
        await using var pricing = new PricingDbContext(
            PricingDatabase
                .Configure(new DbContextOptionsBuilder<PricingDbContext>(), connectionString)
                .Options
        );
        await dbContext.Database.MigrateAsync(cancellationToken);
        await pricing.Database.MigrateAsync(cancellationToken);
        await using (
            var tracking = new TrackingDbContext(
                TrackingDatabase
                    .Configure(new DbContextOptionsBuilder<TrackingDbContext>(), connectionString)
                    .Options
            )
        )
        {
            await tracking.Database.MigrateAsync(cancellationToken);
        }
        await using (
            var notifications = new NotificationsDbContext(
                NotificationsDatabase
                    .Configure(
                        new DbContextOptionsBuilder<NotificationsDbContext>(),
                        connectionString
                    )
                    .Options
            )
        )
        {
            await notifications.Database.MigrateAsync(cancellationToken);
        }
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

        await EnsureEmptyAsync(dbContext, pricing, delivery, cancellationToken);

        await using (
            var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken)
        )
        {
            var connection = (NpgsqlConnection)dbContext.Database.GetDbConnection();
            pricing.Database.SetDbConnection(connection);
            await pricing.Database.UseTransactionAsync(
                transaction.GetDbTransaction(),
                cancellationToken
            );
            pricing.Tariffs.AddRange(TariffCatalog.Default());
            await pricing.SaveChangesAsync(cancellationToken);

            await DataSetLoader.LoadAsync(connection, dataSet, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        await dbContext.Database.ExecuteSqlRawAsync("VACUUM (ANALYZE)", cancellationToken);
    }

    /// <summary>
    /// The seed state is defined from an empty database. A database the application has already
    /// started on holds pickup slots with random identifiers, so it is refused too.
    /// </summary>
    private static async Task EnsureEmptyAsync(
        WaybillDbContext dbContext,
        PricingDbContext pricing,
        DeliveryDbContext delivery,
        CancellationToken cancellationToken
    )
    {
        if (
            await pricing.Tariffs.AnyAsync(cancellationToken)
            || await delivery.PickupSlots.AnyAsync(cancellationToken)
            || await dbContext.Shipments.AnyAsync(cancellationToken)
        )
        {
            throw new InvalidOperationException(
                "The database already holds data. Seed a newly created database, before the application starts on it."
            );
        }
    }
}
