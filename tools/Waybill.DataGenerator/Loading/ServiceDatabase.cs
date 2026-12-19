using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Waybill.DataGenerator.Loading;

/// <summary>The seed state of one service's database.</summary>
internal static class ServiceDatabase
{
    /// <summary>
    /// Migrates the database the way the service does, loads the service's part of the data set in
    /// one transaction, then refreshes the planner statistics.
    /// </summary>
    /// <param name="database">The service's context.</param>
    /// <param name="rows">A table that is empty in a newly created database.</param>
    /// <param name="loadAsync">Copies the rows over the given connection.</param>
    /// <param name="cancellationToken">Cancels the seeding.</param>
    public static async Task SeedAsync<TEntity>(
        DbContext database,
        IQueryable<TEntity> rows,
        Func<NpgsqlConnection, Task> loadAsync,
        CancellationToken cancellationToken
    )
    {
        await database.Database.MigrateAsync(cancellationToken);
        if (await rows.AnyAsync(cancellationToken))
        {
            throw new InvalidOperationException(
                "The service's database already holds data. Seed a newly created database."
            );
        }

        await using (
            var transaction = await database.Database.BeginTransactionAsync(cancellationToken)
        )
        {
            await loadAsync((NpgsqlConnection)database.Database.GetDbConnection());
            await transaction.CommitAsync(cancellationToken);
        }

        await database.Database.ExecuteSqlRawAsync("VACUUM (ANALYZE)", cancellationToken);
    }
}
