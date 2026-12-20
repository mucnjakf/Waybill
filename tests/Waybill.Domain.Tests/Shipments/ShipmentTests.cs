using Waybill.Domain.Tests.Support;
using Waybill.SharedKernel;
using Waybill.Shipments.Domain;
using Waybill.Shipments.Domain.Events;

namespace Waybill.Domain.Tests.Shipments;

public sealed class ShipmentTests
{
    [Fact]
    public void A_new_shipment_is_pending_and_raises_no_events()
    {
        var shipment = TestData.PendingShipment();

        shipment.Status.Should().Be(ShipmentStatus.Pending);
        shipment.CreatedAt.Should().Be(TestData.Now);
        shipment.Parcels.Should().ContainSingle();
        shipment.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void A_shipment_without_parcels_cannot_be_created()
    {
        var act = () =>
            Shipment.Create(
                TrackingNumber.New(),
                TestData.PartyIn("10000"),
                TestData.PartyIn("21000"),
                [],
                ServiceLevel.Standard,
                Money.Eur(6m),
                TestData.Now
            );

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Confirming_records_the_time_and_raises_shipment_confirmed()
    {
        var shipment = TestData.PendingShipment();

        shipment.Confirm(TestData.Now);

        shipment.Status.Should().Be(ShipmentStatus.Confirmed);
        shipment.ConfirmedAt.Should().Be(TestData.Now);
        shipment
            .DomainEvents.Should()
            .ContainSingle()
            .Which.Should()
            .Be(
                new ShipmentConfirmed(
                    shipment.Id,
                    shipment.TrackingNumber,
                    shipment.Sender,
                    shipment.Recipient,
                    TestData.Now
                )
            );
    }

    [Fact]
    public void Rejecting_records_the_reason_and_the_time_and_raises_shipment_rejected()
    {
        var shipment = TestData.PendingShipment();

        shipment.Reject("Payment declined", TestData.Now);

        shipment.Status.Should().Be(ShipmentStatus.Rejected);
        shipment.RejectionReason.Should().Be("Payment declined");
        shipment.RejectedAt.Should().Be(TestData.Now);
        shipment.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<ShipmentRejected>();
    }

    [Fact]
    public void Confirming_twice_is_a_programming_error()
    {
        var shipment = TestData.ConfirmedShipment();

        var act = () => shipment.Confirm(TestData.Now);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Redirecting_changes_only_the_address_of_the_recipient()
    {
        var shipment = TestData.ConfirmedShipment();
        var recipient = shipment.Recipient;
        var address = TestData.AddressIn("31000");

        var redirected = shipment.Redirect(address, TestData.Now).ShouldSucceed();

        shipment.Recipient.Should().Be(recipient with { Address = address });
        shipment.Status.Should().Be(ShipmentStatus.Confirmed);
        shipment.DomainEvents.Should().ContainSingle().Which.Should().Be(redirected);
    }

    [Fact]
    public void A_pending_or_picked_up_shipment_cannot_be_redirected()
    {
        var pickedUp = TestData.ConfirmedShipment();
        pickedUp.MarkPickedUp(TestData.Now);

        foreach (var shipment in new[] { TestData.PendingShipment(), pickedUp })
        {
            var recipient = shipment.Recipient;

            shipment.Redirect(TestData.AddressIn("31000"), TestData.Now).ShouldBeRefused();

            shipment.Recipient.Should().Be(recipient);
            shipment.DomainEvents.Should().BeEmpty();
        }
    }

    [Fact]
    public void A_confirmed_shipment_can_be_cancelled()
    {
        var shipment = TestData.ConfirmedShipment();

        var cancelled = shipment.Cancel(TestData.Now).ShouldSucceed();

        shipment.Status.Should().Be(ShipmentStatus.Cancelled);
        shipment.CancelledAt.Should().Be(TestData.Now);
        shipment.DomainEvents.Should().ContainSingle().Which.Should().Be(cancelled);
    }

    [Fact]
    public void A_pending_shipment_cannot_be_cancelled()
    {
        var shipment = TestData.PendingShipment();

        shipment.Cancel(TestData.Now).ShouldBeRefused();

        shipment.Status.Should().Be(ShipmentStatus.Pending);
        shipment.DomainEvents.Should().BeEmpty();
    }

    [Fact]
    public void A_picked_up_shipment_cannot_be_cancelled()
    {
        var shipment = TestData.ConfirmedShipment();
        shipment.MarkPickedUp(TestData.Now);

        shipment.Cancel(TestData.Now).ShouldBeRefused();

        shipment.Status.Should().Be(ShipmentStatus.PickedUp);
    }

    [Fact]
    public void Pickup_and_delivery_move_a_confirmed_shipment_forward()
    {
        var shipment = TestData.ConfirmedShipment();

        shipment.MarkPickedUp(TestData.Now);
        shipment.MarkDelivered(TestData.Now.AddHours(5));

        shipment.Status.Should().Be(ShipmentStatus.Delivered);
        shipment.PickedUpAt.Should().Be(TestData.Now);
        shipment.DeliveredAt.Should().Be(TestData.Now.AddHours(5));
    }

    [Fact]
    public void Pickup_of_a_pending_shipment_is_ignored()
    {
        var shipment = TestData.PendingShipment();

        shipment.MarkPickedUp(TestData.Now);

        shipment.Status.Should().Be(ShipmentStatus.Pending);
        shipment.PickedUpAt.Should().BeNull();
    }
}
