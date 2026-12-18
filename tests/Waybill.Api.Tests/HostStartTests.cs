using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Waybill.Api.Tests.Support;
using Waybill.Billing.Infrastructure.Persistence;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Delivery.Infrastructure.Persistence;
using Waybill.Notifications.Infrastructure.Persistence;
using Waybill.Pricing.Infrastructure.Persistence;
using Waybill.Shipments.Infrastructure.Persistence;
using Waybill.Tracking.Infrastructure.Persistence;
using Wolverine.Runtime;

namespace Waybill.Api.Tests;

/// <summary>The order in which the host starts its services, which is the order of registration.</summary>
public sealed class HostStartTests(ApiFactory api)
{
    /// <summary>
    /// Shipments' migrations are the monolith's, and the other modules take their tables over from
    /// it. The messaging may deliver an event kept from the last run as soon as it starts, so every
    /// schema must be ready by then.
    /// </summary>
    [Fact]
    public void Shipments_is_migrated_first_and_the_messaging_starts_after_every_module()
    {
        var started = api
            .Services.GetServices<IHostedService>()
            .Select(service =>
                service is IWolverineRuntime ? typeof(IWolverineRuntime) : service.GetType()
            )
            .ToList();
        var migrators = started.Where(IsMigrator).ToList();

        migrators
            .Should()
            .BeEquivalentTo([
                typeof(DatabaseMigrator<ShipmentsDbContext>),
                typeof(DatabaseMigrator<PricingDbContext>),
                typeof(DatabaseMigrator<TrackingDbContext>),
                typeof(DatabaseMigrator<NotificationsDbContext>),
                typeof(DatabaseMigrator<BillingDbContext>),
                typeof(DatabaseMigrator<DeliveryDbContext>),
            ]);
        migrators[0].Should().Be<DatabaseMigrator<ShipmentsDbContext>>();
        started.Should().Contain(typeof(IWolverineRuntime));
        started
            .IndexOf(typeof(IWolverineRuntime))
            .Should()
            .BeGreaterThan(started.FindLastIndex(type => IsMigrator(type)));
    }

    private static bool IsMigrator(Type type) =>
        type.IsGenericType && type.GetGenericTypeDefinition() == typeof(DatabaseMigrator<>);
}
