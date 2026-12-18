using System.Text.Json;
using Waybill.Application;
using Waybill.Application.Common;
using Waybill.BuildingBlocks.Application;
using Waybill.BuildingBlocks.Infrastructure.Messaging;
using Waybill.Domain.Billing;
using Waybill.Domain.Billing.Events;
using Waybill.Domain.Delivery;
using Waybill.Infrastructure.Messaging;
using Waybill.Infrastructure.Tests.Support;
using Waybill.Notifications.Application;
using Waybill.Notifications.Infrastructure;
using Waybill.SharedKernel;
using Waybill.Tracking.Application;
using Waybill.Tracking.Infrastructure;
using DeliveryContracts = Waybill.Delivery.Contracts;
using DeliveryEvents = Waybill.Domain.Delivery.Events;
using ShipmentsContracts = Waybill.Shipments.Contracts;
using ShipmentsEvents = Waybill.Domain.Shipments.Events;

namespace Waybill.Infrastructure.Tests.Messaging;

public sealed class MessagingConfigurationTests
{
    private static readonly ShipmentId Shipment = ShipmentId.New(TestData.Now);

    private static readonly TrackingNumber Tracking = TrackingNumber.New();

    private static readonly CourierId Courier = CourierId.For(TestData.SenderArea, 1);

    private static readonly ShipmentsContracts.ContactDetails Contacts = new(
        TestData.Sender.Email,
        TestData.Recipient.Email,
        TestData.Recipient.Phone
    );

    /// <summary>One integration event of every type, with every field set.</summary>
    public static TheoryData<IIntegrationEvent> IntegrationEventSamples =>
        [
            new ShipmentsContracts.ShipmentConfirmed(Shipment, Tracking, Contacts, TestData.Now),
            new ShipmentsContracts.ShipmentCancelled(Shipment, Tracking, TestData.Now),
            new DeliveryContracts.ParcelPickedUp(Shipment, Tracking, Courier.Value, TestData.Now),
            new DeliveryContracts.DeliveryAttemptFailed(
                Shipment,
                Tracking,
                1,
                "Nobody at home",
                TestData.Now
            ),
            new DeliveryContracts.ParcelDelivered(Shipment, Tracking, "Ivo Ivić", TestData.Now),
        ];

    /// <summary>
    /// One domain event of every type, and the integration event it is published as: none for the
    /// events that no other context consumes.
    /// </summary>
    public static TheoryData<IDomainEvent, IIntegrationEvent?> Publications =>
        new()
        {
            {
                new ShipmentsEvents.ShipmentConfirmed(
                    Shipment,
                    Tracking,
                    TestData.Sender,
                    TestData.Recipient,
                    TestData.Now
                ),
                new ShipmentsContracts.ShipmentConfirmed(Shipment, Tracking, Contacts, TestData.Now)
            },
            {
                new ShipmentsEvents.ShipmentRejected(
                    Shipment,
                    Tracking,
                    "The pickup slot is full.",
                    TestData.Now
                ),
                null
            },
            {
                new ShipmentsEvents.ShipmentCancelled(Shipment, Tracking, TestData.Now),
                new ShipmentsContracts.ShipmentCancelled(Shipment, Tracking, TestData.Now)
            },
            {
                new PaymentCaptured(
                    PaymentId.New(TestData.Now),
                    Shipment,
                    Money.Eur(12.34m),
                    TestData.Now
                ),
                null
            },
            { new PaymentVoided(PaymentId.New(TestData.Now), Shipment, TestData.Now), null },
            {
                new DeliveryEvents.ParcelPickedUp(Shipment, Tracking, Courier, TestData.Now),
                new DeliveryContracts.ParcelPickedUp(
                    Shipment,
                    Tracking,
                    Courier.Value,
                    TestData.Now
                )
            },
            {
                new DeliveryEvents.DeliveryAttemptFailed(
                    Shipment,
                    Tracking,
                    1,
                    "Nobody at home",
                    TestData.Now
                ),
                new DeliveryContracts.DeliveryAttemptFailed(
                    Shipment,
                    Tracking,
                    1,
                    "Nobody at home",
                    TestData.Now
                )
            },
            {
                new DeliveryEvents.ParcelDelivered(Shipment, Tracking, "Ivo Ivić", TestData.Now),
                new DeliveryContracts.ParcelDelivered(Shipment, Tracking, "Ivo Ivić", TestData.Now)
            },
            {
                new DeliveryEvents.DeliveryCancelled(
                    Shipment,
                    Tracking,
                    PickupSlotId.New(TestData.Now),
                    TestData.Now
                ),
                null
            },
        };

    /// <summary>Every consumer of integration events: the application's and the modules'.</summary>
    private static IEnumerable<EventConsumer> Consumers =>
        [.. EventConsumers.All, TrackingModule.EventConsumer, NotificationsModule.EventConsumer];

    [Fact]
    public void The_samples_cover_every_integration_event_type() =>
        IntegrationEventSamples
            .Select(row => row.Data.GetType())
            .Should()
            .BeEquivalentTo(
                ConcreteTypesAssignableTo(
                    typeof(IIntegrationEvent),
                    typeof(ShipmentsContracts.ShipmentConfirmed).Assembly,
                    typeof(DeliveryContracts.ParcelPickedUp).Assembly
                )
            );

    [Fact]
    public void The_publications_cover_every_domain_event_type() =>
        Publications
            .Select(row => row.Data.Item1.GetType())
            .Should()
            .BeEquivalentTo(
                ConcreteTypesAssignableTo(
                    typeof(IDomainEvent),
                    typeof(ShipmentsEvents.ShipmentConfirmed).Assembly
                )
            );

    [Theory]
    [MemberData(nameof(Publications))]
    public void A_domain_event_is_published_as_its_integration_event(
        IDomainEvent domainEvent,
        IIntegrationEvent? integrationEvent
    ) => IntegrationEvents.From(domainEvent).Should().Be(integrationEvent);

    [Theory]
    [MemberData(nameof(IntegrationEventSamples))]
    public void Every_integration_event_survives_the_message_serializer(
        IIntegrationEvent integrationEvent
    )
    {
        var json = new JsonSerializerOptions();
        MessagingServices.ConfigureJson(json);

        var copy = JsonSerializer.Deserialize(
            JsonSerializer.Serialize(integrationEvent, integrationEvent.GetType(), json),
            integrationEvent.GetType(),
            json
        );

        copy.Should().Be(integrationEvent);
    }

    [Fact]
    public void Every_event_handler_is_a_consumer_exactly_once() =>
        Consumers
            .Select(consumer => consumer.Handler)
            .Should()
            .OnlyHaveUniqueItems()
            .And.BeEquivalentTo(
                new[]
                {
                    typeof(ApplicationServices).Assembly,
                    typeof(TrackingApplication).Assembly,
                    typeof(NotificationsApplication).Assembly,
                }
                    .SelectMany(assembly => assembly.GetTypes())
                    .Where(type =>
                        type.GetInterfaces()
                            .Any(i =>
                                i.IsGenericType
                                && i.GetGenericTypeDefinition()
                                    == typeof(IIntegrationEventHandler<>)
                            )
                    )
            );

    [Fact]
    public void Every_consumer_has_its_own_queue() =>
        Consumers.Select(consumer => consumer.Queue).Should().OnlyHaveUniqueItems();

    private static IEnumerable<Type> ConcreteTypesAssignableTo(
        Type type,
        params System.Reflection.Assembly[] assemblies
    ) =>
        assemblies
            .SelectMany(assembly => assembly.GetTypes())
            .Where(candidate => candidate is { IsClass: true, IsAbstract: false })
            .Where(candidate => candidate.IsAssignableTo(type));
}
