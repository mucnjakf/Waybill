using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Waybill.Billing.Infrastructure.Persistence;
using Waybill.Delivery.Infrastructure.Persistence;
using Waybill.Infrastructure.Tests.Support;
using Waybill.Notifications.Infrastructure.Persistence;
using Waybill.Pricing.Infrastructure.Persistence;
using Waybill.Shipments.Infrastructure.Persistence;
using Waybill.Tracking.Infrastructure.Persistence;

namespace Waybill.Infrastructure.Tests.Persistence;

/// <summary>
/// The guard under which every test of this project runs does refuse SQL that leaves a module's
/// schema. Without this test, it could stop working unnoticed.
/// </summary>
public sealed class SchemaGuardTests(PostgresFixture postgres)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task No_module_can_use_the_tables_of_another_one()
    {
        await using var system = await TestSystem.StartAsync(postgres);

        await RefusesAsync<ShipmentsDbContext>(system, $"SELECT 1 FROM delivery.pickup_slots");
        await RefusesAsync<PricingDbContext>(system, $"SELECT 1 FROM delivery.pickup_slots");
        await RefusesAsync<TrackingDbContext>(system, $"SELECT 1 FROM delivery.pickup_slots");
        await RefusesAsync<NotificationsDbContext>(system, $"SELECT 1 FROM delivery.pickup_slots");
        await RefusesAsync<BillingDbContext>(system, $"SELECT 1 FROM delivery.pickup_slots");
        await RefusesAsync<DeliveryDbContext>(system, $"SELECT 1 FROM shipments.shipments");
    }

    private static async Task RefusesAsync<TContext>(TestSystem system, FormattableString sql)
        where TContext : DbContext
    {
        await using var scope = system.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<TContext>();

        var crossing = () => context.Database.ExecuteSqlAsync(sql, Cancellation);

        (await crossing.Should().ThrowAsync<InvalidOperationException>()).WithMessage(
            $"{typeof(TContext).Name} uses another module's schema*"
        );
    }
}
