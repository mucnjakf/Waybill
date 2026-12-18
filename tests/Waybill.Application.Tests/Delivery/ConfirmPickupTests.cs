using Waybill.Application.Tests.Support;
using Waybill.Delivery.Application;
using Waybill.Delivery.Domain;
using Waybill.Delivery.Domain.Events;
using Waybill.SharedKernel;

namespace Waybill.Application.Tests.Delivery;

public sealed class ConfirmPickupTests
{
    private readonly Scenario _scenario = new();

    [Fact]
    public async Task Confirming_pickup_records_the_courier_and_saves()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();
        var courier = CourierId.From("C11-1");

        var deliveryJob = (
            await _scenario
                .ConfirmPickup()
                .ExecuteAsync(
                    new ConfirmPickupCommand(shipment.Id, courier),
                    CancellationToken.None
                )
        ).ShouldSucceed();

        deliveryJob.Status.Should().Be(DeliveryStatus.PickedUp);
        deliveryJob.PickedUpBy.Should().Be(courier);
        deliveryJob.DomainEvents.Should().ContainSingle().Which.Should().BeOfType<ParcelPickedUp>();
        _scenario.DeliveryUnitOfWork.Saves.Should().Be(1);
    }

    [Fact]
    public async Task Confirming_pickup_twice_is_refused()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();
        var command = new ConfirmPickupCommand(shipment.Id, CourierId.From("C11-1"));
        (
            await _scenario.ConfirmPickup().ExecuteAsync(command, CancellationToken.None)
        ).ShouldSucceed();

        (
            await _scenario.ConfirmPickup().ExecuteAsync(command, CancellationToken.None)
        ).ShouldBeRefused();

        _scenario.DeliveryUnitOfWork.Saves.Should().Be(1);
    }

    [Fact]
    public async Task A_shipment_without_a_delivery_job_is_not_found() =>
        (
            await _scenario
                .ConfirmPickup()
                .ExecuteAsync(
                    new ConfirmPickupCommand(ShipmentId.New(TestData.Now), CourierId.From("C11-1")),
                    CancellationToken.None
                )
        ).ShouldBeNotFound();
}
