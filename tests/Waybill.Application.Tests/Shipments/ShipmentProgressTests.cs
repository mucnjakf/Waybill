using Waybill.Application.Tests.Support;
using Waybill.Domain.Delivery;
using Waybill.Domain.Delivery.Events;
using Waybill.Domain.Shipments;

namespace Waybill.Application.Tests.Shipments;

public sealed class ShipmentProgressTests
{
    private readonly Scenario _scenario = new();

    [Fact]
    public async Task Pickup_and_delivery_move_the_shipment_along_with_their_times()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();
        var pickedUpAt = TestData.Now.AddHours(1);
        var deliveredAt = TestData.Now.AddHours(5);
        var progress = _scenario.ShipmentProgress();

        await progress.HandleAsync(
            new ParcelPickedUp(
                shipment.Id,
                shipment.TrackingNumber,
                CourierId.From("C11-1"),
                pickedUpAt
            ),
            CancellationToken.None
        );
        shipment.Status.Should().Be(ShipmentStatus.PickedUp);

        await progress.HandleAsync(
            new ParcelDelivered(shipment.Id, shipment.TrackingNumber, "Ivo Ivić", deliveredAt),
            CancellationToken.None
        );

        shipment.Status.Should().Be(ShipmentStatus.Delivered);
        shipment.PickedUpAt.Should().Be(pickedUpAt);
        shipment.DeliveredAt.Should().Be(deliveredAt);
        _scenario.UnitOfWork.Saves.Should().Be(2);
    }

    [Fact]
    public async Task A_collection_from_a_locker_is_a_delivery()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync(TestData.Locker);
        shipment.MarkPickedUp(TestData.Now);

        await _scenario
            .ShipmentProgress()
            .HandleAsync(
                new ParcelCollected(
                    shipment.Id,
                    shipment.TrackingNumber,
                    TestData.Locker,
                    TestData.Now
                ),
                CancellationToken.None
            );

        shipment.Status.Should().Be(ShipmentStatus.Delivered);
        shipment.DeliveredAt.Should().Be(TestData.Now);
        _scenario.UnitOfWork.Saves.Should().Be(1);
    }
}
