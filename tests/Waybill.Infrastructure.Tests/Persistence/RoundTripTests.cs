using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Waybill.Domain.Billing;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery;
using Waybill.Domain.Notifications;
using Waybill.Domain.Tracking;
using Waybill.Infrastructure.Notifications.Persistence;
using Waybill.Infrastructure.Persistence;
using Waybill.Infrastructure.Tests.Support;

namespace Waybill.Infrastructure.Tests.Persistence;

/// <summary>Every aggregate reads back exactly as it was saved, value objects and JSON included.</summary>
public sealed class RoundTripTests(PostgresFixture postgres)
{
    [Fact]
    public async Task A_shipment_reads_back_with_its_parties_parcels_and_price()
    {
        await using var system = await TestSystem.StartAsync(postgres);
        var shipment = TestData.ShipmentWithTwoParcels();
        shipment.Confirm(TestData.Now);

        await SaveAsync(system, db => db.Shipments.Add(shipment));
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

        await SaveAsync(system, db => db.Shipments.Add(shipment));

        (
            await system.QueryAsync(db =>
                db.Shipments.CountAsync(s => s.TrackingNumber == shipment.TrackingNumber)
            )
        )
            .Should()
            .Be(1);
    }

    [Fact]
    public async Task A_delivery_job_reads_back_with_its_attempts()
    {
        await using var system = await TestSystem.StartAsync(postgres);
        var shipment = TestData.ShipmentWithTwoParcels();
        var slot = await FirstSenderSlotAsync(system);
        var deliveryJob = DeliveryJob.Schedule(
            shipment.Id,
            shipment.TrackingNumber,
            slot,
            CourierId.For(slot.Area, 1),
            TestData.Now
        );
        deliveryJob.ConfirmPickup(CourierId.For(slot.Area, 2), TestData.Now);
        deliveryJob.RecordFailedAttempt("Nobody at home", TestData.Now.AddHours(3));
        deliveryJob.RecordDelivery("Ivo Ivić", TestData.Now.AddDays(1));

        await SaveAsync(system, db =>
        {
            db.Shipments.Add(shipment);
            db.DeliveryJobs.Add(deliveryJob);
        });
        var stored = await system.QueryAsync(db =>
            db.DeliveryJobs.SingleAsync(j => j.ShipmentId == shipment.Id)
        );

        stored
            .Should()
            .BeEquivalentTo(deliveryJob, options => options.Excluding(j => j.DomainEvents));
        stored.Attempts.Should().Equal(deliveryJob.Attempts);
    }

    [Fact]
    public async Task Payments_tracking_events_and_notifications_read_back()
    {
        await using var system = await TestSystem.StartAsync(postgres);
        var shipment = TestData.ShipmentWithTwoParcels();
        var payment = Payment.Authorized(shipment.Id, shipment.Price, "AUTH-1", TestData.Now);
        var trackingEvent = TrackingEvent.Record(
            shipment.TrackingNumber,
            shipment.Id,
            TrackingEventType.Booked,
            "The shipment was booked.",
            TestData.Now
        );

        await SaveAsync(system, db =>
        {
            db.Shipments.Add(shipment);
            db.Payments.Add(payment);
            db.TrackingEvents.Add(trackingEvent);
        });

        (await system.QueryAsync(db => db.Payments.SingleAsync()))
            .Should()
            .BeEquivalentTo(payment, options => options.Excluding(p => p.DomainEvents));
        (await system.QueryAsync(db => db.TrackingEvents.SingleAsync()))
            .Should()
            .BeEquivalentTo(trackingEvent);
    }

    [Fact]
    public async Task A_notification_and_the_contacts_read_back_from_the_service_database()
    {
        var connectionString = postgres.NewDatabase();
        var contacts = ShipmentContacts.Record(
            ShipmentId.New(TestData.Now),
            TestData.Sender.Email,
            TestData.Recipient.Email,
            TestData.Recipient.Phone
        );
        var notification = Notification.Failed(
            contacts.ShipmentId,
            NotificationChannel.Sms,
            contacts.RecipientPhone,
            NotificationTemplate.DeliveryAttemptFailed,
            "Timed out",
            TestData.Now
        );

        await using (var dbContext = OpenNotifications(connectionString))
        {
            await dbContext.Database.MigrateAsync(TestContext.Current.CancellationToken);
            dbContext.Add(contacts);
            dbContext.Add(notification);
            await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var stored = OpenNotifications(connectionString);
        (await stored.Notifications.SingleAsync(TestContext.Current.CancellationToken))
            .Should()
            .BeEquivalentTo(notification);
        (await stored.ShipmentContacts.SingleAsync(TestContext.Current.CancellationToken))
            .Should()
            .BeEquivalentTo(contacts);
    }

    [Fact]
    public async Task The_schema_refuses_a_payment_for_a_shipment_that_does_not_exist()
    {
        await using var system = await TestSystem.StartAsync(postgres);
        var payment = Payment.Authorized(
            ShipmentId.New(TestData.Now),
            Money.Eur(10m),
            "AUTH-1",
            TestData.Now
        );

        var save = () => SaveAsync(system, db => db.Payments.Add(payment));

        await save.Should().ThrowAsync<DbUpdateException>();
    }

    internal static Task<PickupSlot> FirstSenderSlotAsync(TestSystem system) =>
        system.QueryAsync(db =>
            db.PickupSlots.Where(s =>
                    s.Area == TestData.SenderArea && s.Date == TestSystem.FirstPickupDate
                )
                .OrderBy(s => s.WindowStart)
                .FirstAsync()
        );

    private static Task SaveAsync(TestSystem system, Action<WaybillDbContext> change) =>
        system.InScopeAsync(async provider =>
        {
            var dbContext = provider.GetRequiredService<WaybillDbContext>();
            change(dbContext);
            await dbContext.SaveChangesAsync();
        });

    private static NotificationsDbContext OpenNotifications(string connectionString) =>
        new(
            NotificationsDatabase
                .Configure(new DbContextOptionsBuilder<NotificationsDbContext>(), connectionString)
                .Options
        );
}
