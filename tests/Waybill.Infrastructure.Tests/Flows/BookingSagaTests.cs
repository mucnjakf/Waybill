using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Waybill.Billing.Application;
using Waybill.Billing.Contracts;
using Waybill.Billing.Domain;
using Waybill.Delivery.Contracts;
using Waybill.Infrastructure.Tests.Persistence;
using Waybill.Infrastructure.Tests.Support;
using Waybill.Notifications.Application;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;
using Waybill.Shipments.Domain;
using Waybill.Shipments.Infrastructure.Persistence;
using Wolverine;

namespace Waybill.Infrastructure.Tests.Flows;

/// <summary>
/// The booking saga on the real database and message store, when a step fails or a message arrives
/// twice.
/// </summary>
public sealed class BookingSagaTests(PostgresFixture postgres)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_booking_that_is_not_saved_is_not_started()
    {
        await using var system = await StartAsync();
        var slot = await RoundTripTests.FirstSenderSlotAsync(system);

        var session = await system.TrackAsync(async provider =>
        {
            var shipment = TestData.ShipmentWithTwoParcels();
            provider.GetRequiredService<IShipmentRepository>().Add(shipment);
            await provider
                .GetRequiredService<IBookingProcess>()
                .StartAsync(StartOf(shipment, slot.Id));
            // From here on the table refuses every row, so the save fails.
            await provider
                .GetRequiredService<ShipmentsDbContext>()
                .Database.ExecuteSqlAsync(
                    $"ALTER TABLE shipments.shipments ADD CONSTRAINT no_rows CHECK (false) NOT VALID",
                    Cancellation
                );
            var save = () =>
                provider
                    .GetRequiredService<IShipmentsUnitOfWork>()
                    .SaveChangesAsync(CancellationToken.None);
            await save.Should().ThrowAsync<DbUpdateException>();
        });

        session.Executed.Envelopes().Should().BeEmpty();
        (await system.QueryAsync(db => db.BookingSagas.CountAsync())).Should().Be(0);
        (await system.QueryBillingAsync(db => db.Payments.CountAsync())).Should().Be(0);
    }

    [Fact]
    public async Task A_step_that_fails_is_retried_and_the_booking_goes_on()
    {
        await using var system = await StartAsync(services =>
        {
            services.AddSingleton<FailOnce>();
            services.Replace(ServiceDescriptor.Scoped<IBillingUnitOfWork, FailingOnceUnitOfWork>());
        });
        var slot = await RoundTripTests.FirstSenderSlotAsync(system);
        var shipment = TestData.ShipmentWithTwoParcels();

        await system.TrackAsync(
            provider => BookAsync(provider, shipment, slot.Id),
            tracking => tracking.DoNotAssertOnExceptionsDetected()
        );

        (await StatusAsync(system, shipment.Id)).Should().Be(ShipmentStatus.Confirmed);
        (await system.QueryBillingAsync(db => db.Payments.SingleAsync()))
            .Status.Should()
            .Be(PaymentStatus.Authorized);
        system.Services.GetRequiredService<FailOnce>().Failures.Should().Be(1);
    }

    [Fact]
    public async Task A_booking_started_by_the_previous_version_is_confirmed_without_a_delivery_area()
    {
        await using var system = await StartAsync();
        var slot = await RoundTripTests.FirstSenderSlotAsync(system);
        var shipment = TestData.ShipmentWithTwoParcels();

        await system.InScopeAsync(provider =>
            BookAsync(
                provider,
                shipment,
                StartOf(shipment, slot.Id) with
                {
                    DeliveryPostalCode = null,
                }
            )
        );

        (await StatusAsync(system, shipment.Id)).Should().Be(ShipmentStatus.Confirmed);
        (await system.QueryDeliveryAsync(db => db.DeliveryJobs.SingleAsync()))
            .DeliveryArea.Should()
            .BeNull();
    }

    [Fact]
    public async Task A_repeated_message_of_a_finished_booking_changes_nothing()
    {
        await using var system = await StartAsync();
        var slot = await RoundTripTests.FirstSenderSlotAsync(system);
        var shipment = TestData.ShipmentWithTwoParcels();
        await system.InScopeAsync(provider => BookAsync(provider, shipment, slot.Id));

        object[] messages =
        [
            StartOf(shipment, slot.Id),
            new AuthorizePayment(shipment.Id, shipment.Price),
            new PaymentAuthorized(shipment.Id),
            new SchedulePickup(
                shipment.Id,
                shipment.TrackingNumber,
                slot.Id,
                shipment.Recipient.Address.PostalCode
            ),
            new PickupScheduled(shipment.Id),
            new ConfirmShipment(shipment.Id),
        ];
        foreach (var message in messages)
        {
            await system.InScopeAsync(provider =>
                provider.GetRequiredService<IMessageBus>().SendAsync(message).AsTask()
            );
        }

        (await StatusAsync(system, shipment.Id)).Should().Be(ShipmentStatus.Confirmed);
        (await system.QueryAsync(db => db.BookingSagas.CountAsync())).Should().Be(0);
        (await system.QueryBillingAsync(db => db.Payments.CountAsync())).Should().Be(1);
        (await system.QueryDeliveryAsync(db => db.DeliveryJobs.CountAsync())).Should().Be(1);
        (
            await system.QueryDeliveryAsync(db =>
                db.PickupSlots.Where(s => s.Id == slot.Id).Select(s => s.Reserved).SingleAsync()
            )
        )
            .Should()
            .Be(1);
        (await system.QueryTrackingAsync(db => db.TrackingEvents.CountAsync()))
            .Should()
            .Be(1, "the confirmation is published once");
    }

    [Fact]
    public async Task A_rejected_booking_that_is_started_again_stays_rejected_and_reserves_nothing()
    {
        await using var system = await StartAsync(slotCapacity: 1);
        var slot = await RoundTripTests.FirstSenderSlotAsync(system);
        var first = TestData.ShipmentWithTwoParcels();
        var rejected = TestData.ShipmentWithTwoParcels();
        await system.InScopeAsync(provider => BookAsync(provider, first, slot.Id));
        await system.InScopeAsync(provider => BookAsync(provider, rejected, slot.Id));
        await system.InScopeAsync(provider =>
            provider
                .GetRequiredService<CancelShipment>()
                .ExecuteAsync(first.Id, CancellationToken.None)
        );

        await system.InScopeAsync(provider =>
            provider
                .GetRequiredService<IMessageBus>()
                .SendAsync(StartOf(rejected, slot.Id))
                .AsTask()
        );

        (await StatusAsync(system, rejected.Id)).Should().Be(ShipmentStatus.Rejected);
        (await system.QueryDeliveryAsync(db => db.DeliveryJobs.SingleAsync()))
            .ShipmentId.Should()
            .Be(first.Id, "the slot that became free is not taken by the old booking");
    }

    private Task<TestSystem> StartAsync(
        Action<IServiceCollection>? configure = null,
        int slotCapacity = 10
    ) =>
        TestSystem.StartAsync(
            postgres,
            services =>
            {
                services.Replace(ServiceDescriptor.Scoped<IPaymentProvider, FakePaymentProvider>());
                services.Replace(
                    ServiceDescriptor.Scoped<INotificationProvider, FakeNotificationProvider>()
                );
                configure?.Invoke(services);
            },
            slotCapacity
        );

    private static async Task BookAsync(
        IServiceProvider provider,
        Shipment shipment,
        PickupSlotId slotId
    ) => await BookAsync(provider, shipment, StartOf(shipment, slotId));

    private static async Task BookAsync(
        IServiceProvider provider,
        Shipment shipment,
        StartBooking startBooking
    )
    {
        provider.GetRequiredService<IShipmentRepository>().Add(shipment);
        await provider.GetRequiredService<IBookingProcess>().StartAsync(startBooking);
        await provider
            .GetRequiredService<IShipmentsUnitOfWork>()
            .SaveChangesAsync(CancellationToken.None);
    }

    private static StartBooking StartOf(Shipment shipment, PickupSlotId slotId) =>
        new(
            shipment.Id,
            shipment.TrackingNumber,
            slotId,
            shipment.Price,
            shipment.Recipient.Address.PostalCode
        );

    private static Task<ShipmentStatus> StatusAsync(TestSystem system, ShipmentId id) =>
        system.QueryAsync(db =>
            db.Shipments.Where(s => s.Id == id).Select(s => s.Status).SingleAsync()
        );
}
