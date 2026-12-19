using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Waybill.Infrastructure.Tests.Support;
using Waybill.Notifications.Application;
using Waybill.Shipments.Application;
using Waybill.Shipments.Contracts;
using Waybill.Tracking.Application;

namespace Waybill.Infrastructure.Tests.Messaging;

public sealed class EventDeliveryTests(PostgresFixture postgres)
{
    [Fact]
    public async Task A_failing_consumer_does_not_stop_the_others_and_its_event_is_kept()
    {
        await using var system = await TestSystem.StartAsync(postgres, services =>
        {
            services.Replace(
                ServiceDescriptor.Scoped<INotificationProvider, FakeNotificationProvider>()
            );
            services.Replace(
                ServiceDescriptor.Scoped<ITrackingEventRepository, FailingTrackingEvents>()
            );
        });
        var shipment = TestData.ShipmentWithTwoParcels();
        shipment.Confirm(TestData.Now);

        var session = await system.TrackAsync(
            async provider =>
            {
                provider.GetRequiredService<IShipmentRepository>().Add(shipment);
                await provider
                    .GetRequiredService<IShipmentsUnitOfWork>()
                    .SaveChangesAsync(CancellationToken.None);
            },
            tracking => tracking.DoNotAssertOnExceptionsDetected()
        );

        session.MovedToErrorQueue.MessagesOf<ShipmentConfirmed>().Should().ContainSingle();
        (await system.QueryNotificationsAsync(db => db.Notifications.CountAsync()))
            .Should()
            .Be(1, "the notifications consumer is not affected by the tracking failure");
        (
            await system.QueryAsync(db =>
                db.Database.SqlQuery<int>(
                        $"SELECT count(*)::int AS \"Value\" FROM wolverine.wolverine_dead_letters"
                    )
                    .SingleAsync()
            )
        )
            .Should()
            .Be(1, "a failed event stays in the database, where it can be replayed");
    }
}
