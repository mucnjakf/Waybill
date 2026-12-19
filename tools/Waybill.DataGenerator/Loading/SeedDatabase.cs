using Microsoft.EntityFrameworkCore;
using Waybill.DataGenerator.Rows;
using Waybill.Shipments.Infrastructure.Persistence;

namespace Waybill.DataGenerator.Loading;

/// <summary>What is left of the monolith's part of the data set: the shipments.</summary>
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
        await ServiceDatabase.SeedAsync(
            shipments,
            shipments.Shipments,
            connection => DataSetLoader.LoadAsync(connection, dataSet, cancellationToken),
            cancellationToken
        );
    }
}
