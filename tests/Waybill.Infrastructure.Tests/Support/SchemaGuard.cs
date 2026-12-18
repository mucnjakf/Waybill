using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Waybill.Billing.Infrastructure.Persistence;
using Waybill.Delivery.Infrastructure.Persistence;
using Waybill.Notifications.Infrastructure.Persistence;
using Waybill.Pricing.Infrastructure.Persistence;
using Waybill.Shipments.Infrastructure.Persistence;
using Waybill.Tracking.Infrastructure.Persistence;

namespace Waybill.Infrastructure.Tests.Support;

/// <summary>
/// Fails every command that names another module's schema, or the monolith's, before it reaches the
/// database. A context's model cannot map a foreign table, but hand-written SQL could use one.
/// Migrations are exempt: they take tables over from the monolith's schema.
/// </summary>
internal static class SchemaGuard
{
    private static readonly string[] Schemas =
    [
        ShipmentsDatabase.MigrationsHistorySchema,
        ShipmentsDbContext.Schema,
        PricingDbContext.Schema,
        TrackingDbContext.Schema,
        NotificationsDbContext.Schema,
        BillingDbContext.Schema,
        DeliveryDbContext.Schema,
    ];

    extension(IServiceCollection services)
    {
        /// <summary>Guards the context of every module.</summary>
        public IServiceCollection AddSchemaGuards() =>
            services
                .AddSchemaGuard<ShipmentsDbContext>(ShipmentsDbContext.Schema)
                .AddSchemaGuard<PricingDbContext>(PricingDbContext.Schema)
                .AddSchemaGuard<TrackingDbContext>(TrackingDbContext.Schema)
                .AddSchemaGuard<NotificationsDbContext>(NotificationsDbContext.Schema)
                .AddSchemaGuard<BillingDbContext>(BillingDbContext.Schema)
                .AddSchemaGuard<DeliveryDbContext>(DeliveryDbContext.Schema);

        private IServiceCollection AddSchemaGuard<TContext>(string ownSchema)
            where TContext : DbContext
        {
            var others = string.Join('|', Schemas.Where(schema => schema != ownSchema));
            var foreignTable = new Regex($"""\b({others})"?\.""", RegexOptions.IgnoreCase);

            return services.ConfigureDbContext<TContext>(options =>
                options.LogTo(
                    (id, _) => id == RelationalEventId.CommandExecuting,
                    data => Check((CommandEventData)data, foreignTable)
                )
            );
        }
    }

    private static void Check(CommandEventData data, Regex foreignTable)
    {
        if (
            data.CommandSource != CommandSource.Migrations
            && foreignTable.IsMatch(data.Command.CommandText)
        )
        {
            throw new InvalidOperationException(
                $"{data.Context?.GetType().Name} uses another module's schema: {data.Command.CommandText}"
            );
        }
    }
}
