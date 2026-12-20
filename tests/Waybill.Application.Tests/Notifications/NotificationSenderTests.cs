using Waybill.Application.Tests.Support;
using Waybill.BuildingBlocks.Application;
using Waybill.BuildingBlocks.Application.Providers;
using Waybill.Delivery.Contracts;
using Waybill.Notifications.Application;
using Waybill.Notifications.Domain;
using Waybill.SharedKernel;
using Waybill.Shipments.Contracts;

namespace Waybill.Application.Tests.Notifications;

public sealed class NotificationSenderTests
{
    private static readonly ShipmentId ShipmentId = ShipmentId.New(TestData.Now);

    private static readonly TrackingNumber TrackingNumber = TrackingNumber.New();

    private static readonly ShipmentConfirmed Confirmed = new(
        ShipmentId,
        TrackingNumber,
        new ContactDetails(
            TestData.Sender.Email,
            TestData.Recipient.Email,
            TestData.Recipient.Phone
        ),
        TestData.Now
    );

    private readonly Scenario _scenario = new();

    [Fact]
    public async Task The_sender_is_told_by_email_that_the_booking_is_confirmed()
    {
        await _scenario.NotificationSender().HandleAsync(Confirmed, CancellationToken.None);

        var notification = _scenario.Notifications.All.Should().ContainSingle().Subject;
        notification.Status.Should().Be(NotificationStatus.Sent);
        notification.Channel.Should().Be(NotificationChannel.Email);
        notification.Recipient.Should().Be(TestData.Sender.Email);
        notification.Template.Should().Be(NotificationTemplate.BookingConfirmed);
        notification.ProviderMessageId.Should().Be("MSG-1");
        _scenario.NotificationsUnitOfWork.Saves.Should().Be(1);
    }

    [Fact]
    public async Task The_confirmation_keeps_the_contact_details_once()
    {
        var sender = _scenario.NotificationSender();

        await sender.HandleAsync(Confirmed, CancellationToken.None);
        await sender.HandleAsync(Confirmed, CancellationToken.None);

        var contacts = _scenario.ShipmentContacts.All.Should().ContainSingle().Subject;
        contacts.ShipmentId.Should().Be(ShipmentId);
        contacts.SenderEmail.Should().Be(TestData.Sender.Email);
        contacts.RecipientEmail.Should().Be(TestData.Recipient.Email);
        contacts.RecipientPhone.Should().Be(TestData.Recipient.Phone);
    }

    [Fact]
    public async Task The_recipient_is_told_by_sms_that_a_delivery_attempt_failed()
    {
        var sender = _scenario.NotificationSender();
        await sender.HandleAsync(Confirmed, CancellationToken.None);

        await sender.HandleAsync(
            new DeliveryAttemptFailed(
                ShipmentId,
                TrackingNumber,
                1,
                "Nobody at home",
                TestData.Now
            ),
            CancellationToken.None
        );

        var message = _scenario.NotificationProvider.Sent[^1];
        message.Channel.Should().Be(NotificationChannel.Sms);
        message.Recipient.Should().Be(TestData.Recipient.Phone);
        message.TrackingNumber.Should().Be(TrackingNumber);
    }

    [Fact]
    public async Task The_recipient_gets_the_pickup_code_by_sms_and_the_sender_learns_of_the_collection()
    {
        var sender = _scenario.NotificationSender();
        await sender.HandleAsync(Confirmed, CancellationToken.None);

        await sender.HandleAsync(
            new ParcelPlacedInLocker(
                ShipmentId,
                TrackingNumber,
                TestData.Locker,
                "123456",
                TestData.Now
            ),
            CancellationToken.None
        );
        await sender.HandleAsync(
            new ParcelCollected(ShipmentId, TrackingNumber, TestData.Locker, TestData.Now),
            CancellationToken.None
        );

        _scenario
            .NotificationProvider.Sent.Skip(1)
            .Should()
            .Equal(
                new NotificationMessage(
                    NotificationChannel.Sms,
                    TestData.Recipient.Phone,
                    NotificationTemplate.ParcelInLocker,
                    TrackingNumber,
                    "123456"
                ),
                new NotificationMessage(
                    NotificationChannel.Email,
                    TestData.Sender.Email,
                    NotificationTemplate.ParcelDelivered,
                    TrackingNumber
                )
            );
        _scenario.Notifications.All.Select(n => n.PickupCode).Should().Equal(null, "123456", null);
    }

    [Fact]
    public async Task A_provider_failure_is_recorded_as_a_failed_notification()
    {
        var sender = _scenario.NotificationSender();
        await sender.HandleAsync(Confirmed, CancellationToken.None);
        _scenario.NotificationProvider.NextDelivery = new ProviderFailure("Timed out");

        await sender.HandleAsync(
            new ShipmentCancelled(ShipmentId, TrackingNumber, TestData.Now),
            CancellationToken.None
        );

        var notification = _scenario.Notifications.All[^1];
        notification.Status.Should().Be(NotificationStatus.Failed);
        notification.Error.Should().Be("Timed out");
        notification.Template.Should().Be(NotificationTemplate.BookingCancelled);
    }

    [Fact]
    public async Task A_milestone_before_the_confirmation_is_too_early_and_nothing_is_sent()
    {
        var act = () =>
            _scenario
                .NotificationSender()
                .HandleAsync(
                    new ParcelPickedUp(ShipmentId, TrackingNumber, "C11-1", TestData.Now),
                    CancellationToken.None
                );

        await act.Should().ThrowAsync<EarlyEventException>();
        _scenario.NotificationProvider.Sent.Should().BeEmpty();
        _scenario.Notifications.All.Should().BeEmpty();
    }
}
