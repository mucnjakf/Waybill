using Microsoft.EntityFrameworkCore;
using Waybill.Billing.Infrastructure.Persistence;
using Waybill.DataGenerator.Loading;
using Waybill.DataGenerator.Rows;
using Waybill.DataGenerator.Tests.Support;
using Waybill.Delivery.Domain;
using Waybill.Delivery.Infrastructure.Persistence;
using Waybill.Notifications.Infrastructure.Persistence;
using Waybill.Pricing.Infrastructure.Persistence;
using Waybill.SharedKernel;
using Waybill.Shipments.Domain;
using Waybill.Shipments.Infrastructure.Persistence;
using Waybill.Tracking.Infrastructure.Persistence;

namespace Waybill.DataGenerator.Tests;

/// <summary>
/// Loads a data set into PostgreSQL and reads it back through the application's own model, so a
/// column, a value format or a JSON property that EF Core would not read fails here.
/// </summary>
public sealed class SeedDatabaseTests(PostgresFixture postgres)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_seeded_database_reads_back_through_the_application_model()
    {
        var dataSet = TestDataSets.Generate(shipments: 400);
        var connectionString = postgres.NewDatabase();
        var notificationsConnectionString = postgres.NewDatabase();
        var trackingConnectionString = postgres.NewDatabase();
        var pricingConnectionString = postgres.NewDatabase();
        var billingConnectionString = postgres.NewDatabase();
        var deliveryConnectionString = postgres.NewDatabase();

        await SeedShipmentsDatabase.SeedAsync(connectionString, dataSet, Cancellation);
        await SeedNotificationsDatabase.SeedAsync(
            notificationsConnectionString,
            dataSet,
            Cancellation
        );
        await SeedTrackingDatabase.SeedAsync(trackingConnectionString, dataSet, Cancellation);
        await SeedPricingDatabase.SeedAsync(pricingConnectionString, Cancellation);
        await SeedBillingDatabase.SeedAsync(billingConnectionString, dataSet, Cancellation);
        await SeedDeliveryDatabase.SeedAsync(deliveryConnectionString, dataSet, Cancellation);

        await using var shipments = OpenShipments(connectionString);
        (await shipments.Shipments.ToListAsync(Cancellation)).Should().HaveCount(400);
        await using var delivery = OpenDelivery(deliveryConnectionString);
        (await delivery.DeliveryJobs.ToListAsync(Cancellation)).Should().HaveCount(400);
        (await delivery.PickupSlots.ToListAsync(Cancellation))
            .Sum(s => s.Reserved)
            .Should()
            .Be(dataSet.PickupSlots.Sum(s => s.Reserved));
        await using var billing = OpenBilling(billingConnectionString);
        (await billing.Payments.ToListAsync(Cancellation)).Should().HaveCount(400);
        await using var pricing = OpenPricing(pricingConnectionString);
        (await pricing.Tariffs.CountAsync(Cancellation)).Should().Be(60);
        await using var tracking = OpenTracking(trackingConnectionString);
        (await tracking.TrackingEvents.ToListAsync(Cancellation))
            .Should()
            .HaveSameCount(dataSet.TrackingEvents);
        await using var notifications = OpenNotifications(notificationsConnectionString);
        (await notifications.Notifications.ToListAsync(Cancellation))
            .Should()
            .HaveSameCount(dataSet.Notifications);
        var contacts = await notifications.ShipmentContacts.ToListAsync(Cancellation);
        contacts
            .Should()
            .HaveCount(
                dataSet.Shipments.Count(s =>
                    s.Status is not (ShipmentStatus.Pending or ShipmentStatus.Rejected)
                )
            );
        contacts
            .Select(c => c.ShipmentId.Value)
            .Should()
            .Contain(
                dataSet.Notifications.Select(n => n.ShipmentId).Distinct(),
                "every shipment with notifications can be notified again"
            );
    }

    [Fact]
    public async Task Parcels_and_delivery_attempts_read_back_with_their_values()
    {
        var dataSet = TestDataSets.Generate(shipments: 400);
        var connectionString = postgres.NewDatabase();
        var deliveryConnectionString = postgres.NewDatabase();
        var generated = dataSet.DeliveryJobs.First(j => j.Attempts.Count > 1);
        var shipmentRow = dataSet.Shipments.Single(s => s.Id == generated.ShipmentId);
        await SeedShipmentsDatabase.SeedAsync(connectionString, dataSet, Cancellation);
        await SeedDeliveryDatabase.SeedAsync(deliveryConnectionString, dataSet, Cancellation);

        await using var shipments = OpenShipments(connectionString);
        await using var delivery = OpenDelivery(deliveryConnectionString);
        var job = await delivery.DeliveryJobs.SingleAsync(
            j => j.ShipmentId == ShipmentId.From(generated.ShipmentId),
            Cancellation
        );
        var shipment = await shipments.Shipments.SingleAsync(
            s => s.Id == ShipmentId.From(generated.ShipmentId),
            Cancellation
        );

        job.Attempts.Select(a => (a.AttemptedAt, a.Successful, a.ReceivedBy, a.FailureReason))
            .Should()
            .Equal(
                generated.Attempts.Select(a =>
                    (a.AttemptedAt, a.Successful, a.ReceivedBy, a.FailureReason)
                )
            );
        job.Status.Should().Be(DeliveryStatus.Delivered);
        shipment
            .Parcels.Select(p => (p.WeightKg, p.LengthCm, p.WidthCm, p.HeightCm))
            .Should()
            .Equal(
                shipmentRow.Parcels.Select(p => (p.WeightKg, p.LengthCm, p.WidthCm, p.HeightCm))
            );
        shipment.Sender.Address.City.Should().Be(shipmentRow.Sender.Address.City);
    }

    [Fact]
    public Task A_database_that_already_holds_data_is_refused() =>
        ShouldRefuseASecondSeedAsync(SeedShipmentsDatabase.SeedAsync);

    [Fact]
    public Task A_notifications_database_that_already_holds_data_is_refused() =>
        ShouldRefuseASecondSeedAsync(SeedNotificationsDatabase.SeedAsync);

    [Fact]
    public Task A_tracking_database_that_already_holds_data_is_refused() =>
        ShouldRefuseASecondSeedAsync(SeedTrackingDatabase.SeedAsync);

    [Fact]
    public Task A_pricing_database_that_already_holds_data_is_refused() =>
        ShouldRefuseASecondSeedAsync(
            (connectionString, _, cancellationToken) =>
                SeedPricingDatabase.SeedAsync(connectionString, cancellationToken)
        );

    [Fact]
    public Task A_billing_database_that_already_holds_data_is_refused() =>
        ShouldRefuseASecondSeedAsync(SeedBillingDatabase.SeedAsync);

    [Fact]
    public Task A_delivery_database_that_already_holds_data_is_refused() =>
        ShouldRefuseASecondSeedAsync(SeedDeliveryDatabase.SeedAsync);

    private async Task ShouldRefuseASecondSeedAsync(
        Func<string, DataSet, CancellationToken, Task> seedAsync
    )
    {
        var connectionString = postgres.NewDatabase();
        var dataSet = TestDataSets.Generate(shipments: 50);
        await seedAsync(connectionString, dataSet, Cancellation);

        var again = () => seedAsync(connectionString, dataSet, Cancellation);

        await again
            .Should()
            .ThrowAsync<InvalidOperationException>()
            .WithMessage("*already holds data*");
    }

    private static ShipmentsDbContext OpenShipments(string connectionString) =>
        new(
            ShipmentsDatabase
                .Configure(new DbContextOptionsBuilder<ShipmentsDbContext>(), connectionString)
                .Options
        );

    private static PricingDbContext OpenPricing(string connectionString) =>
        new(
            PricingDatabase
                .Configure(new DbContextOptionsBuilder<PricingDbContext>(), connectionString)
                .Options
        );

    private static DeliveryDbContext OpenDelivery(string connectionString) =>
        new(
            DeliveryDatabase
                .Configure(new DbContextOptionsBuilder<DeliveryDbContext>(), connectionString)
                .Options
        );

    private static BillingDbContext OpenBilling(string connectionString) =>
        new(
            BillingDatabase
                .Configure(new DbContextOptionsBuilder<BillingDbContext>(), connectionString)
                .Options
        );

    private static NotificationsDbContext OpenNotifications(string connectionString) =>
        new(
            NotificationsDatabase
                .Configure(new DbContextOptionsBuilder<NotificationsDbContext>(), connectionString)
                .Options
        );

    private static TrackingDbContext OpenTracking(string connectionString) =>
        new(
            TrackingDatabase
                .Configure(new DbContextOptionsBuilder<TrackingDbContext>(), connectionString)
                .Options
        );
}
