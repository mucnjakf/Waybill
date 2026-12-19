using Waybill.Application.Common.Events;
using Waybill.Application.Tests.Support;
using Waybill.Delivery.Contracts;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery;
using Waybill.Shipments.Contracts;
using DeliveryEvents = Waybill.Domain.Delivery.Events;
using ShipmentEvents = Waybill.Domain.Shipments.Events;

namespace Waybill.Application.Tests.Common;

public sealed class IntegrationEventsTests
{
    private static readonly ShipmentId Shipment = ShipmentId.New(TestData.Now);
    private static readonly TrackingNumber Tracking = TrackingNumber.New();

    /// <summary>The domain events the Notifications service reports, and what is published for them.</summary>
    public static TheoryData<IDomainEvent, IIntegrationEvent> Publications =>
        new()
        {
            {
                new ShipmentEvents.ShipmentConfirmed(
                    Shipment,
                    Tracking,
                    TestData.Sender,
                    TestData.Recipient,
                    TestData.Now
                ),
                new ShipmentConfirmed(
                    Shipment.Value,
                    Tracking.Value,
                    new ContactDetails(
                        TestData.Sender.Email,
                        TestData.Recipient.Email,
                        TestData.Recipient.Phone
                    ),
                    TestData.Now
                )
            },
            {
                new ShipmentEvents.ShipmentCancelled(Shipment, Tracking, TestData.Now),
                new ShipmentCancelled(Shipment.Value, Tracking.Value, TestData.Now)
            },
            {
                new DeliveryEvents.ParcelPickedUp(
                    Shipment,
                    Tracking,
                    CourierId.From("C11-1"),
                    TestData.Now
                ),
                new ParcelPickedUp(Shipment.Value, Tracking.Value, "C11-1", TestData.Now)
            },
            {
                new DeliveryEvents.DeliveryAttemptFailed(
                    Shipment,
                    Tracking,
                    1,
                    "Nobody at home",
                    TestData.Now
                ),
                new DeliveryAttemptFailed(
                    Shipment.Value,
                    Tracking.Value,
                    1,
                    "Nobody at home",
                    TestData.Now
                )
            },
            {
                new DeliveryEvents.ParcelDelivered(Shipment, Tracking, "Ivo Ivić", TestData.Now),
                new ParcelDelivered(Shipment.Value, Tracking.Value, "Ivo Ivić", TestData.Now)
            },
        };

    [Theory]
    [MemberData(nameof(Publications))]
    public void A_reported_domain_event_is_published(
        IDomainEvent domainEvent,
        IIntegrationEvent integrationEvent
    ) => IntegrationEvents.From(domainEvent).Should().Be(integrationEvent);

    [Fact]
    public void An_event_nobody_reports_stays_inside_the_monolith() =>
        IntegrationEvents
            .From(new ShipmentEvents.ShipmentRejected(Shipment, Tracking, "Full", TestData.Now))
            .Should()
            .BeNull();
}
