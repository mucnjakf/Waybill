using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Waybill.Application.Tests.Fakes;
using Waybill.Billing.Application;
using Waybill.BuildingBlocks.Application;
using Waybill.Delivery.Application;
using Waybill.Notifications.Application;
using Waybill.Shipments.Application;
using Waybill.Tracking.Application;

namespace Waybill.Application.Tests;

public sealed class ApplicationServicesTests
{
    public static TheoryData<Type, Type> HandledEvents =>
        [
            .. new[]
            {
                typeof(ShipmentsApplication).Assembly,
                typeof(TrackingApplication).Assembly,
                typeof(NotificationsApplication).Assembly,
                typeof(BillingApplication).Assembly,
                typeof(DeliveryApplication).Assembly,
            }
                .SelectMany(assembly => assembly.GetTypes())
                .Where(type => type is { IsClass: true, IsAbstract: false })
                .SelectMany(type =>
                    type.GetInterfaces()
                        .Where(i =>
                            i.IsGenericType
                            && i.GetGenericTypeDefinition() == typeof(IIntegrationEventHandler<>)
                        )
                        .Select(i => (type, i))
                ),
        ];

    [Fact]
    public void Every_registered_service_can_be_created() =>
        BuildServiceProvider().Should().NotBeNull("ValidateOnBuild creates every registration");

    [Theory]
    [MemberData(nameof(HandledEvents))]
    public void Every_event_handler_is_registered_so_the_messaging_can_create_it(
        Type handlerType,
        Type handlerInterface
    )
    {
        using var scope = BuildServiceProvider().CreateScope();

        scope.ServiceProvider.GetService(handlerType).Should().BeAssignableTo(handlerInterface);
    }

    private static ServiceProvider BuildServiceProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton(TimeProvider.System);
        services.AddShipmentsApplication();
        services.AddTrackingApplication();
        services.AddScoped<ITrackingEventRepository, InMemoryTrackingEvents>();
        services.AddBillingApplication();
        services.AddScoped<IBillingUnitOfWork, FakeBillingUnitOfWork>();
        services.AddDeliveryApplication();
        services.AddScoped<IDeliveryUnitOfWork, FakeDeliveryUnitOfWork>();
        services.AddScoped<IDelivery, InProcessDelivery>();
        services.AddNotificationsApplication();
        services.AddScoped<IShipmentContactsRepository, InMemoryShipmentContacts>();
        services.AddScoped<INotificationsUnitOfWork, FakeNotificationsUnitOfWork>();
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddScoped<IShipmentRepository, InMemoryShipments>();
        services.AddScoped<IPaymentRepository, InMemoryPayments>();
        services.AddScoped<IDeliveryJobRepository, InMemoryDeliveryJobs>();
        services.AddScoped<IPickupSlotRepository, InMemoryPickupSlots>();
        services.AddScoped<IPricing, InProcessPricing>();
        services.AddScoped<INotificationRepository, InMemoryNotifications>();
        services.AddScoped<IPaymentProvider, FakePaymentProvider>();
        services.AddScoped<INotificationProvider, FakeNotificationProvider>();
        services.AddScoped<IShipmentsUnitOfWork, FakeShipmentsUnitOfWork>();
        services.AddScoped<IBookingProcess, FakeBookingProcess>();
        return services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }
        );
    }
}
