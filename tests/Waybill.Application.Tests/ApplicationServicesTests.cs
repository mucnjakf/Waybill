using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Waybill.Application.Billing;
using Waybill.Application.Common;
using Waybill.Application.Common.Events;
using Waybill.Application.Delivery;
using Waybill.Application.Notifications;
using Waybill.Application.Pricing;
using Waybill.Application.Shipments;
using Waybill.Application.Tests.Fakes;
using Waybill.Application.Tracking;
using Waybill.Domain.Delivery.Events;

namespace Waybill.Application.Tests;

public sealed class ApplicationServicesTests
{
    public static TheoryData<Type, Type> HandledEvents =>
        [
            .. typeof(ApplicationServices)
                .Assembly.GetTypes()
                .Where(type => type is { IsClass: true, IsAbstract: false })
                .SelectMany(type =>
                    type.GetInterfaces()
                        .Where(i =>
                            i.IsGenericType
                            && i.GetGenericTypeDefinition() == typeof(IDomainEventHandler<>)
                        )
                        .Select(i => (type, i))
                ),
        ];

    [Fact]
    public void Every_registered_service_can_be_created() =>
        BuildServiceProvider().Should().NotBeNull("ValidateOnBuild creates every registration");

    [Theory]
    [MemberData(nameof(HandledEvents))]
    public void Every_event_handler_is_registered_for_each_event_it_handles(
        Type handlerType,
        Type handlerInterface
    )
    {
        using var scope = BuildServiceProvider().CreateScope();

        scope
            .ServiceProvider.GetServices(handlerInterface)
            .Should()
            .ContainSingle(handler => handler!.GetType() == handlerType);
    }

    [Fact]
    public void Pickup_changes_state_before_it_calls_the_notification_provider()
    {
        using var scope = BuildServiceProvider().CreateScope();

        scope
            .ServiceProvider.GetServices<IDomainEventHandler<ParcelPickedUp>>()
            .Select(handler => handler.GetType())
            .Should()
            .Equal(
                typeof(ShipmentProgress),
                typeof(PaymentSettlement),
                typeof(TrackingTimelineUpdater),
                typeof(NotificationSender)
            );
    }

    private static ServiceProvider BuildServiceProvider()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddScoped<IShipmentRepository, InMemoryShipments>();
        services.AddScoped<IPaymentRepository, InMemoryPayments>();
        services.AddScoped<IDeliveryJobRepository, InMemoryDeliveryJobs>();
        services.AddScoped<IPickupSlotRepository, InMemoryPickupSlots>();
        services.AddScoped<ITariffRepository, InMemoryTariffs>();
        services.AddScoped<ITrackingEventRepository, InMemoryTrackingEvents>();
        services.AddScoped<INotificationRepository, InMemoryNotifications>();
        services.AddScoped<IPricing, FakePricing>();
        services.AddScoped<IPaymentProvider, FakePaymentProvider>();
        services.AddScoped<INotificationProvider, FakeNotificationProvider>();
        services.AddScoped<IUnitOfWork, FakeUnitOfWork>();
        return services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }
        );
    }
}
