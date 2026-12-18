using Microsoft.EntityFrameworkCore;
using Waybill.Billing.Infrastructure.Persistence;
using Waybill.Delivery.Infrastructure.Persistence;
using Waybill.Notifications.Infrastructure.Persistence;
using Waybill.Pricing.Infrastructure.Persistence;
using Waybill.Shipments.Infrastructure.Persistence;
using Waybill.Tracking.Infrastructure.Persistence;

namespace Waybill.Infrastructure.Tests.Support;

/// <summary>Each context on its own, outside a host, as the API configures it.</summary>
internal static class ModuleContexts
{
    public static ShipmentsDbContext Shipments(string connectionString) =>
        new(
            ShipmentsDatabase
                .Configure(new DbContextOptionsBuilder<ShipmentsDbContext>(), connectionString)
                .Options
        );

    public static BillingDbContext Billing(string connectionString) =>
        new(
            BillingDatabase
                .Configure(new DbContextOptionsBuilder<BillingDbContext>(), connectionString)
                .Options
        );

    public static DeliveryDbContext Delivery(string connectionString) =>
        new(
            DeliveryDatabase
                .Configure(new DbContextOptionsBuilder<DeliveryDbContext>(), connectionString)
                .Options
        );

    public static NotificationsDbContext Notifications(string connectionString) =>
        new(
            NotificationsDatabase
                .Configure(new DbContextOptionsBuilder<NotificationsDbContext>(), connectionString)
                .Options
        );

    public static PricingDbContext Pricing(string connectionString) =>
        new(
            PricingDatabase
                .Configure(new DbContextOptionsBuilder<PricingDbContext>(), connectionString)
                .Options
        );

    public static TrackingDbContext Tracking(string connectionString) =>
        new(
            TrackingDatabase
                .Configure(new DbContextOptionsBuilder<TrackingDbContext>(), connectionString)
                .Options
        );
}
