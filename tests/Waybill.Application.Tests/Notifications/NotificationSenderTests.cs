using Waybill.Application.Common.Providers;
using Waybill.Application.Notifications;
using Waybill.Application.Tests.Support;
using Waybill.Domain.Delivery;
using Waybill.Domain.Delivery.Events;
using Waybill.Domain.Notifications;
using Waybill.Domain.Shipments.Events;

namespace Waybill.Application.Tests.Notifications;

public sealed class NotificationSenderTests
{
    private readonly Scenario _scenario = new();

    [Fact]
    public async Task The_sender_is_told_by_email_that_the_booking_is_confirmed()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();

        await _scenario
            .NotificationSender()
            .HandleAsync(
                new ShipmentConfirmed(shipment.Id, shipment.TrackingNumber, TestData.Now),
                CancellationToken.None
            );

        var notification = _scenario.Notifications.All.Should().ContainSingle().Subject;
        notification.Status.Should().Be(NotificationStatus.Sent);
        notification.Channel.Should().Be(NotificationChannel.Email);
        notification.Recipient.Should().Be(TestData.Sender.Email);
        notification.Template.Should().Be(NotificationTemplate.BookingConfirmed);
        notification.ProviderMessageId.Should().Be("MSG-1");
        _scenario.UnitOfWork.Saves.Should().Be(1);
    }

    [Fact]
    public async Task The_recipient_is_told_by_sms_that_a_delivery_attempt_failed()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();

        await _scenario
            .NotificationSender()
            .HandleAsync(
                new DeliveryAttemptFailed(
                    shipment.Id,
                    shipment.TrackingNumber,
                    1,
                    "Nobody at home",
                    TestData.Now
                ),
                CancellationToken.None
            );

        var message = _scenario.NotificationProvider.Sent.Should().ContainSingle().Subject;
        message.Channel.Should().Be(NotificationChannel.Sms);
        message.Recipient.Should().Be(TestData.Recipient.Phone);
        message.TrackingNumber.Should().Be(shipment.TrackingNumber);
    }

    [Fact]
    public async Task The_recipient_gets_the_pickup_code_by_sms_and_the_sender_learns_of_the_collection()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync(TestData.Locker);
        var sender = _scenario.NotificationSender();

        await sender.HandleAsync(
            new ParcelPlacedInLocker(
                shipment.Id,
                shipment.TrackingNumber,
                TestData.Locker,
                PickupCode.From("123456"),
                TestData.Now
            ),
            CancellationToken.None
        );
        await sender.HandleAsync(
            new ParcelCollected(
                shipment.Id,
                shipment.TrackingNumber,
                TestData.Locker,
                TestData.Now
            ),
            CancellationToken.None
        );

        _scenario
            .NotificationProvider.Sent.Should()
            .Equal(
                new NotificationMessage(
                    NotificationChannel.Sms,
                    TestData.Recipient.Phone,
                    NotificationTemplate.ParcelInLocker,
                    shipment.TrackingNumber,
                    "123456"
                ),
                new NotificationMessage(
                    NotificationChannel.Email,
                    TestData.Sender.Email,
                    NotificationTemplate.ParcelDelivered,
                    shipment.TrackingNumber
                )
            );
        _scenario.Notifications.All.Select(n => n.PickupCode).Should().Equal("123456", null);
    }

    [Fact]
    public async Task A_provider_failure_is_recorded_as_a_failed_notification()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();
        _scenario.NotificationProvider.NextDelivery = new ProviderFailure("Timed out");

        await _scenario
            .NotificationSender()
            .HandleAsync(
                new ShipmentCancelled(shipment.Id, shipment.TrackingNumber, TestData.Now),
                CancellationToken.None
            );

        var notification = _scenario.Notifications.All.Should().ContainSingle().Subject;
        notification.Status.Should().Be(NotificationStatus.Failed);
        notification.Error.Should().Be("Timed out");
        notification.Template.Should().Be(NotificationTemplate.BookingCancelled);
    }
}
