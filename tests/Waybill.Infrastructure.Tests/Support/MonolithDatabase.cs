using Microsoft.EntityFrameworkCore;
using Waybill.Shipments.Domain;
using Waybill.Shipments.Infrastructure.Persistence;

namespace Waybill.Infrastructure.Tests.Support;

/// <summary>Brings a database to the state in which the monolith left it at one of its migrations.</summary>
internal static class MonolithDatabase
{
    extension(ShipmentsDbContext monolith)
    {
        /// <summary>
        /// Creates the monolith's tables as of <paramref name="migration"/>, holding the given
        /// shipments. The model writes shipments to the schema they are in today, so they are saved
        /// at the newest migration, and the later migrations are then reverted.
        /// </summary>
        public async Task MigrateMonolithToAsync(
            string migration,
            IReadOnlyList<Shipment> shipments,
            CancellationToken cancellationToken
        )
        {
            await monolith.Database.MigrateAsync(cancellationToken);
            monolith.Shipments.AddRange(shipments);
            await monolith.SaveChangesAsync(cancellationToken);
            await monolith.Database.MigrateAsync(migration, cancellationToken);
        }
    }
}
