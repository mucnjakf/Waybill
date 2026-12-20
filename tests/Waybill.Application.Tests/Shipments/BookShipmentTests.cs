using Waybill.Application.Tests.Support;
using Waybill.Delivery.Domain;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;
using Waybill.Shipments.Domain;

namespace Waybill.Application.Tests.Shipments;

public sealed class BookShipmentTests
{
    private readonly Scenario _scenario = new();

    [Fact]
    public async Task A_booking_is_saved_as_pending_and_its_saga_is_started()
    {
        var slot = _scenario.OpenSlot();

        var shipment = (await BookAsync(Scenario.BookingIn(slot))).ShouldSucceed();

        shipment.Status.Should().Be(ShipmentStatus.Pending);
        shipment.CreatedAt.Should().Be(TestData.Now);
        shipment.Price.Should().Be(Money.Eur(6.00m), "2 kg, Standard, Regional costs 5.00 × 1.20");
        shipment.DomainEvents.Should().BeEmpty();
        _scenario.Shipments.All.Should().ContainSingle().Which.Should().BeSameAs(shipment);
        _scenario
            .BookingProcess.Started.Should()
            .Equal(
                new StartBooking(shipment.Id, shipment.TrackingNumber, slot.Id, Money.Eur(6.00m))
            );
        _scenario.ShipmentsUnitOfWork.Saves.Should().Be(1);
    }

    [Fact]
    public async Task Nothing_is_reserved_within_the_request()
    {
        var slot = _scenario.OpenSlot();

        (await BookAsync(Scenario.BookingIn(slot))).ShouldSucceed();

        _scenario.PaymentProvider.Calls.Should().BeEmpty();
        _scenario.PickupSlots.ReservedIn(slot.Id).Should().Be(0);
    }

    [Fact]
    public async Task A_booking_to_a_locker_is_priced_as_one_and_passes_the_locker_on()
    {
        var slot = _scenario.OpenSlot();

        var shipment = (await BookAsync(Scenario.BookingIn(slot, TestData.Locker))).ShouldSucceed();

        shipment.LockerId.Should().Be(TestData.Locker);
        shipment.Price.Should().Be(Money.Eur(5.40m), "10 % less than to the door");
        _scenario
            .BookingProcess.Started.Should()
            .ContainSingle()
            .Which.LockerId.Should()
            .Be(TestData.Locker);
    }

    [Fact]
    public async Task An_unknown_pickup_slot_is_refused_before_anything_happens()
    {
        var unknownSlot = TestData.SlotIn(TestData.SenderArea);

        (await BookAsync(Scenario.BookingIn(unknownSlot))).ShouldBeRefused();

        NothingHappened();
    }

    [Fact]
    public async Task A_pickup_slot_in_another_area_is_refused_before_anything_happens()
    {
        var otherArea = DeliveryArea.From(TestData.SenderArea.Value % DeliveryArea.Count + 1);
        var slot = _scenario.PickupSlots.Add(TestData.SlotIn(otherArea));

        (await BookAsync(Scenario.BookingIn(slot))).ShouldBeRefused();

        NothingHappened();
    }

    private Task<Result<Shipment>> BookAsync(BookShipmentCommand command) =>
        _scenario.BookShipment().ExecuteAsync(command, CancellationToken.None);

    private void NothingHappened()
    {
        _scenario.Shipments.All.Should().BeEmpty();
        _scenario.BookingProcess.Started.Should().BeEmpty();
        _scenario.ShipmentsUnitOfWork.Saves.Should().Be(0);
    }
}
