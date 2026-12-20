using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Waybill.Billing.Application;
using Waybill.Billing.Domain;
using Waybill.Delivery.Domain;
using Waybill.Delivery.Infrastructure.Persistence;
using Waybill.Infrastructure.Tests.Support;
using Waybill.Notifications.Application;
using Waybill.Notifications.Domain;
using Waybill.SharedKernel;
using Waybill.Shipments.Infrastructure.Persistence;
using Waybill.Tracking.Application;
using Waybill.Tracking.Domain;

namespace Waybill.Infrastructure.Tests.Persistence;

/// <summary>Every aggregate reads back exactly as it was saved, value objects and JSON included.</summary>
public sealed class RoundTripTests(PostgresFixture postgres)
{
    [Fact]
    public async Task A_shipment_reads_back_with_its_parties_parcels_price_and_locker()
    {
        await using var system = await TestSystem.StartAsync(postgres);
        var shipment = TestData.ShipmentWithTwoParcels(TestData.Locker);
        shipment.Confirm(TestData.Now);

        await SaveAsync<ShipmentsDbContext>(system, db => db.Shipments.Add(shipment));
        var stored = await system.QueryAsync(db =>
            db.Shipments.SingleAsync(s => s.Id == shipment.Id)
        );

        stored.Should().BeEquivalentTo(shipment, options => options.Excluding(s => s.DomainEvents));
        stored.Parcels.Should().Equal(shipment.Parcels);
    }

    [Fact]
    public async Task A_shipment_is_found_by_its_tracking_number()
    {
        await using var system = await TestSystem.StartAsync(postgres);
        var shipment = TestData.ShipmentWithTwoParcels();

        await SaveAsync<ShipmentsDbContext>(system, db => db.Shipments.Add(shipment));

        (
            await system.QueryAsync(db =>
                db.Shipments.CountAsync(s => s.TrackingNumber == shipment.TrackingNumber)
            )
        )
            .Should()
            .Be(1);
    }

    [Fact]
    public async Task A_delivery_job_reads_back_with_its_attempts_and_the_code_for_its_locker()
    {
        await using var system = await TestSystem.StartAsync(postgres);
        var shipment = TestData.ShipmentWithTwoParcels();
        var slot = await FirstSenderSlotAsync(system);
        var deliveryJob = DeliveryJob.Schedule(
            shipment.Id,
            shipment.TrackingNumber,
            slot,
            CourierId.For(slot.Area, 1),
            TestData.Now,
            TestData.Locker
        );
        deliveryJob.ConfirmPickup(CourierId.For(slot.Area, 2), TestData.Now);
        deliveryJob.RecordFailedAttempt("Nobody at home", TestData.Now.AddHours(3));
        deliveryJob.PlaceInLocker(PickupCode.New(), TestData.Now.AddDays(1));

        await SaveAsync<DeliveryDbContext>(system, db => db.DeliveryJobs.Add(deliveryJob));
        var stored = await system.QueryDeliveryAsync(db =>
            db.DeliveryJobs.SingleAsync(j => j.ShipmentId == shipment.Id)
        );

        stored
            .Should()
            .BeEquivalentTo(deliveryJob, options => options.Excluding(j => j.DomainEvents));
        stored.Attempts.Should().Equal(deliveryJob.Attempts);
    }

    [Fact]
    public async Task Payments_read_back()
    {
        await using var system = await TestSystem.StartAsync(postgres);
        var payment = Payment.Authorized(
            ShipmentId.New(TestData.Now),
            Money.Eur(12.34m),
            "AUTH-1",
            TestData.Now
        );

        await SavePaymentAsync(system, payment);

        (await system.QueryBillingAsync(db => db.Payments.SingleAsync()))
            .Should()
            .BeEquivalentTo(payment, options => options.Excluding(p => p.DomainEvents));
    }

    [Fact]
    public async Task Notifications_and_contact_details_read_back()
    {
        await using var system = await TestSystem.StartAsync(postgres);
        var shipmentId = ShipmentId.New(TestData.Now);
        var notification = Notification.Failed(
            shipmentId,
            NotificationChannel.Sms,
            "+385922222222",
            NotificationTemplate.ParcelInLocker,
            "Timed out",
            TestData.Now,
            "123456"
        );
        var contacts = ShipmentContacts.Record(
            shipmentId,
            "sender@example.com",
            "recipient@example.com",
            "+385922222222"
        );

        await system.InScopeAsync(async provider =>
        {
            provider.GetRequiredService<INotificationRepository>().Add(notification);
            provider.GetRequiredService<IShipmentContactsRepository>().Add(contacts);
            await provider
                .GetRequiredService<INotificationsUnitOfWork>()
                .SaveChangesAsync(CancellationToken.None);
        });

        (await system.QueryNotificationsAsync(db => db.Notifications.SingleAsync()))
            .Should()
            .BeEquivalentTo(notification);
        (await system.QueryNotificationsAsync(db => db.ShipmentContacts.SingleAsync()))
            .Should()
            .BeEquivalentTo(contacts);
    }

    [Fact]
    public async Task Tracking_events_read_back()
    {
        await using var system = await TestSystem.StartAsync(postgres);
        var trackingEvent = TrackingEvent.Record(
            TrackingNumber.New(),
            ShipmentId.New(TestData.Now),
            TrackingEventType.Booked,
            "The shipment was booked.",
            TestData.Now
        );

        await system.InScopeAsync(provider =>
            provider
                .GetRequiredService<ITrackingEventRepository>()
                .AddAsync(trackingEvent, CancellationToken.None)
        );

        (await system.QueryTrackingAsync(db => db.TrackingEvents.SingleAsync()))
            .Should()
            .BeEquivalentTo(trackingEvent);
    }

    [Fact]
    public async Task The_schema_refuses_a_second_payment_for_a_shipment()
    {
        await using var system = await TestSystem.StartAsync(postgres);
        var shipmentId = ShipmentId.New(TestData.Now);
        await SavePaymentAsync(
            system,
            Payment.Authorized(shipmentId, Money.Eur(10m), "AUTH-1", TestData.Now)
        );

        var save = () =>
            SavePaymentAsync(
                system,
                Payment.Authorized(shipmentId, Money.Eur(10m), "AUTH-2", TestData.Now)
            );

        await save.Should().ThrowAsync<DbUpdateException>();
    }

    private static Task SavePaymentAsync(TestSystem system, Payment payment) =>
        system.InScopeAsync(async provider =>
        {
            provider.GetRequiredService<IPaymentRepository>().Add(payment);
            await provider
                .GetRequiredService<IBillingUnitOfWork>()
                .SaveChangesAsync(CancellationToken.None);
        });

    internal static Task<PickupSlot> FirstSenderSlotAsync(TestSystem system) =>
        system.QueryDeliveryAsync(db =>
            db.PickupSlots.Where(s =>
                    s.Area == TestData.SenderArea && s.Date == TestSystem.FirstPickupDate
                )
                .OrderBy(s => s.WindowStart)
                .FirstAsync()
        );

    private static Task SaveAsync<TContext>(TestSystem system, Action<TContext> change)
        where TContext : DbContext =>
        system.InScopeAsync(async provider =>
        {
            var dbContext = provider.GetRequiredService<TContext>();
            change(dbContext);
            await dbContext.SaveChangesAsync();
        });
}
