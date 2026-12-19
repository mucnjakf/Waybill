using Microsoft.EntityFrameworkCore;
using Npgsql;
using Waybill.DataGenerator.Rows;
using Waybill.Domain.Pricing;
using Waybill.Infrastructure.Persistence;

namespace Waybill.DataGenerator.Loading;

/// <summary>
/// Creates the seed state of the monolith's database: its schema, the tariff table, and its part of the
/// generated data set, all in one transaction, then fresh planner statistics.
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
        await dbContext.Database.MigrateAsync(cancellationToken);
        await EnsureEmptyAsync(dbContext, cancellationToken);

        await using (
            var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken)
        )
        {
            dbContext.Tariffs.AddRange(TariffCatalog.Default());
            await dbContext.SaveChangesAsync(cancellationToken);
            await DataSetLoader.LoadAsync(
                (NpgsqlConnection)dbContext.Database.GetDbConnection(),
                dataSet,
                cancellationToken
            );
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
        CancellationToken cancellationToken
    )
    {
        if (
            await dbContext.Tariffs.AnyAsync(cancellationToken)
            || await dbContext.PickupSlots.AnyAsync(cancellationToken)
            || await dbContext.Shipments.AnyAsync(cancellationToken)
        )
        {
            throw new InvalidOperationException(
                "The database already holds data. Seed a newly created database, before the application starts on it."
            );
        }
    }
}
