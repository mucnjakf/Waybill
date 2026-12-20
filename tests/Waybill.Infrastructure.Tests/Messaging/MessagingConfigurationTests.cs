using System.Text.Json;
using Waybill.Billing.Application;
using Waybill.Billing.Contracts;
using Waybill.Billing.Infrastructure;
using Waybill.BuildingBlocks.Application;
using Waybill.BuildingBlocks.Infrastructure.Messaging;
using Waybill.Delivery.Application;
using Waybill.Delivery.Contracts;
using Waybill.Delivery.Domain;
using Waybill.Infrastructure.Tests.Support;
using Waybill.Notifications.Application;
using Waybill.Notifications.Infrastructure;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;
using Waybill.Shipments.Infrastructure;
using Waybill.Tracking.Application;
using Waybill.Tracking.Infrastructure;
using DeliveryContracts = Waybill.Delivery.Contracts;
using DeliveryEvents = Waybill.Delivery.Domain.Events;
using ShipmentsContracts = Waybill.Shipments.Contracts;
using ShipmentsEvents = Waybill.Shipments.Domain.Events;

namespace Waybill.Infrastructure.Tests.Messaging;

public sealed class MessagingConfigurationTests
{
    private static readonly ShipmentId Shipment = ShipmentId.New(TestData.Now);

    private static readonly TrackingNumber Tracking = TrackingNumber.New();

    private static readonly CourierId Courier = CourierId.For(TestData.SenderArea, 1);

    private static readonly PickupSlotId Slot = PickupSlotId.New(TestData.Now);

    private static readonly Money Price = Money.Eur(6.05m);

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
            new DeliveryContracts.ParcelPlacedInLocker(
                Shipment,
                Tracking,
                TestData.Locker,
                "123456",
                TestData.Now
            ),
            new DeliveryContracts.ParcelCollected(
                Shipment,
                Tracking,
                TestData.Locker,
                TestData.Now
            ),
        ];

    /// <summary>One message of every type a booking or a cancellation sends or receives.</summary>
    public static TheoryData<object> BookingMessageSamples =>
        [
            new StartBooking(Shipment, Tracking, Slot, Price),
            new StartBooking(Shipment, Tracking, Slot, Price, TestData.Locker),
            new AuthorizePayment(Shipment, Price),
            new PaymentAuthorized(Shipment),
            new PaymentRefused(Shipment, "Card expired"),
            new SchedulePickup(Shipment, Tracking, Slot),
            new SchedulePickup(Shipment, Tracking, Slot, TestData.Locker),
            new PickupScheduled(Shipment),
            new PickupRefused(Shipment, "Full"),
            new VoidPayment(Shipment),
            new ConfirmShipment(Shipment),
            new RejectShipment(Shipment, "Full"),
            new CancelPickup(Shipment, TestData.Now),
            new PickupCancellation(Shipment, RefusalReason: null),
            new PickupCancellation(Shipment, "Picked up"),
        ];

    /// <summary>
    /// One domain event of every type Shipments raises, and the integration event it is published as:
    /// none for the events that no other context consumes.
    /// </summary>
    public static TheoryData<IDomainEvent, IIntegrationEvent?> ShipmentsPublications =>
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
        };

    /// <summary>The same for the domain events Delivery raises.</summary>
    public static TheoryData<IDomainEvent, IIntegrationEvent?> DeliveryPublications =>
        new()
        {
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
                new DeliveryEvents.ParcelPlacedInLocker(
                    Shipment,
                    Tracking,
                    TestData.Locker,
                    PickupCode.From("123456"),
                    TestData.Now
                ),
                new DeliveryContracts.ParcelPlacedInLocker(
                    Shipment,
                    Tracking,
                    TestData.Locker,
                    "123456",
                    TestData.Now
                )
            },
            {
                new DeliveryEvents.ParcelCollected(
                    Shipment,
                    Tracking,
                    TestData.Locker,
                    TestData.Now
                ),
                new DeliveryContracts.ParcelCollected(
                    Shipment,
                    Tracking,
                    TestData.Locker,
                    TestData.Now
                )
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

    /// <summary>The consumers of integration events, one per module that has any.</summary>
    private static IEnumerable<EventConsumer> Consumers =>
        [
            ShipmentsModule.EventConsumer,
            BillingModule.EventConsumer,
            TrackingModule.EventConsumer,
            NotificationsModule.EventConsumer,
        ];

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
    public void The_shipments_publications_cover_every_domain_event_of_shipments() =>
        ShouldCoverEveryDomainEvent(
            ShipmentsPublications,
            typeof(ShipmentsEvents.ShipmentConfirmed).Assembly
        );

    [Fact]
    public void The_delivery_publications_cover_every_domain_event_of_delivery() =>
        ShouldCoverEveryDomainEvent(
            DeliveryPublications,
            typeof(DeliveryEvents.ParcelPickedUp).Assembly
        );

    [Theory]
    [MemberData(nameof(ShipmentsPublications))]
    public void Shipments_publishes_a_domain_event_as_its_integration_event(
        IDomainEvent domainEvent,
        IIntegrationEvent? integrationEvent
    ) => ShipmentsIntegrationEvents.From(domainEvent).Should().Be(integrationEvent);

    [Theory]
    [MemberData(nameof(DeliveryPublications))]
    public void Delivery_publishes_a_domain_event_as_its_integration_event(
        IDomainEvent domainEvent,
        IIntegrationEvent? integrationEvent
    ) => DeliveryIntegrationEvents.From(domainEvent).Should().Be(integrationEvent);

    [Theory]
    [MemberData(nameof(IntegrationEventSamples))]
    public void Every_integration_event_survives_the_message_serializer(
        IIntegrationEvent integrationEvent
    ) => ShouldSurviveTheSerializer(integrationEvent);

    [Theory]
    [MemberData(nameof(BookingMessageSamples))]
    public void Every_booking_message_survives_the_message_serializer(object message) =>
        ShouldSurviveTheSerializer(message);

    private static void ShouldSurviveTheSerializer(object message)
    {
        var json = new JsonSerializerOptions();
        MessagingServices.ConfigureJson(json);

        var copy = JsonSerializer.Deserialize(
            JsonSerializer.Serialize(message, message.GetType(), json),
            message.GetType(),
            json
        );

        copy.Should().Be(message);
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
                    typeof(ShipmentsApplication).Assembly,
                    typeof(BillingApplication).Assembly,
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

    private static void ShouldCoverEveryDomainEvent(
        TheoryData<IDomainEvent, IIntegrationEvent?> publications,
        System.Reflection.Assembly domainAssembly
    ) =>
        publications
            .Select(row => row.Data.Item1.GetType())
            .Should()
            .BeEquivalentTo(ConcreteTypesAssignableTo(typeof(IDomainEvent), domainAssembly));

    private static IEnumerable<Type> ConcreteTypesAssignableTo(
        Type type,
        params System.Reflection.Assembly[] assemblies
    ) =>
        assemblies
            .SelectMany(assembly => assembly.GetTypes())
            .Where(candidate => candidate is { IsClass: true, IsAbstract: false })
            .Where(candidate => candidate.IsAssignableTo(type));
}
