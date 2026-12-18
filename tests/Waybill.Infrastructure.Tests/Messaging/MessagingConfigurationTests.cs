using System.Text.Json;
using Waybill.Application;
using Waybill.Application.Common.Events;
using Waybill.Domain.Billing;
using Waybill.Domain.Billing.Events;
using Waybill.Domain.Delivery;
using Waybill.Domain.Delivery.Events;
using Waybill.Domain.Shipments.Events;
using Waybill.Infrastructure.Messaging;
using Waybill.Infrastructure.Tests.Support;
using Waybill.SharedKernel;

namespace Waybill.Infrastructure.Tests.Messaging;

public sealed class MessagingConfigurationTests
{
    private static readonly ShipmentId Shipment = ShipmentId.New(TestData.Now);

    private static readonly TrackingNumber Tracking = TrackingNumber.New();

    /// <summary>One event of every type, with every field set.</summary>
    public static TheoryData<IDomainEvent> Events =>
        [
            new ShipmentConfirmed(Shipment, Tracking, TestData.Now),
            new ShipmentRejected(Shipment, Tracking, "The pickup slot is full.", TestData.Now),
            new ShipmentCancelled(Shipment, Tracking, TestData.Now),
            new PaymentCaptured(
                PaymentId.New(TestData.Now),
                Shipment,
                Money.Eur(12.34m),
                TestData.Now
            ),
            new PaymentVoided(PaymentId.New(TestData.Now), Shipment, TestData.Now),
            new ParcelPickedUp(
                Shipment,
                Tracking,
                CourierId.For(TestData.SenderArea, 1),
                TestData.Now
            ),
            new DeliveryAttemptFailed(Shipment, Tracking, 1, "Nobody at home", TestData.Now),
            new ParcelDelivered(Shipment, Tracking, "Ivo Ivić", TestData.Now),
            new DeliveryCancelled(Shipment, Tracking, PickupSlotId.New(TestData.Now), TestData.Now),
        ];

    [Fact]
    public void The_samples_cover_every_domain_event_type() =>
        Events
            .Select(row => row.Data.GetType())
            .Should()
            .BeEquivalentTo(
                typeof(ShipmentConfirmed)
                    .Assembly.GetTypes()
                    .Where(type => type is { IsClass: true, IsAbstract: false })
                    .Where(type => type.IsAssignableTo(typeof(IDomainEvent)))
            );

    [Theory]
    [MemberData(nameof(Events))]
    public void Every_domain_event_survives_the_message_serializer(IDomainEvent domainEvent)
    {
        var json = new JsonSerializerOptions();
        MessagingServices.ConfigureJson(json);

        var copy = JsonSerializer.Deserialize(
            JsonSerializer.Serialize(domainEvent, domainEvent.GetType(), json),
            domainEvent.GetType(),
            json
        );

        copy.Should().Be(domainEvent);
    }

    [Fact]
    public void Every_event_handler_is_a_consumer_exactly_once() =>
        EventConsumers
            .All.Select(consumer => consumer.Handler)
            .Should()
            .OnlyHaveUniqueItems()
            .And.BeEquivalentTo(
                typeof(ApplicationServices)
                    .Assembly.GetTypes()
                    .Where(type =>
                        type.GetInterfaces()
                            .Any(i =>
                                i.IsGenericType
                                && i.GetGenericTypeDefinition() == typeof(IDomainEventHandler<>)
                            )
                    )
            );

    [Fact]
    public void Every_consumer_has_its_own_queue() =>
        EventConsumers.All.Select(consumer => consumer.Queue).Should().OnlyHaveUniqueItems();
}
