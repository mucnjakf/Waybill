using Waybill.Application.Common;
using Waybill.Application.Tests.Support;
using Waybill.Domain.Common;
using Waybill.Domain.Delivery;
using Waybill.Domain.Delivery.Events;

namespace Waybill.Application.Tests.Delivery;

public sealed class CollectParcelsTests
{
    private static readonly PickupCode Code = PickupCode.From("123456");

    private readonly Scenario _scenario = new();

    [Fact]
    public async Task The_right_code_delivers_the_parcels()
    {
        var shipmentId = await ShipmentInLockerAsync();

        var deliveryJob = (await CollectAsync(shipmentId, Code)).ShouldSucceed();

        deliveryJob.Status.Should().Be(DeliveryStatus.Delivered);
        deliveryJob
            .DomainEvents.Should()
            .ContainSingle()
            .Which.Should()
            .BeOfType<ParcelCollected>();
        _scenario.UnitOfWork.Saves.Should().Be(1);
    }

    [Fact]
    public async Task A_wrong_code_is_refused_and_not_saved()
    {
        var shipmentId = await ShipmentInLockerAsync();

        (await CollectAsync(shipmentId, PickupCode.From("654321"))).ShouldBeRefused();

        _scenario.UnitOfWork.Saves.Should().Be(0);
    }

    [Fact]
    public async Task A_shipment_without_a_delivery_job_is_not_found() =>
        (await CollectAsync(ShipmentId.New(TestData.Now), Code)).ShouldBeNotFound();

    private async Task<ShipmentId> ShipmentInLockerAsync()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync(TestData.Locker);
        var deliveryJob = _scenario.DeliveryJobs.All.Single();
        deliveryJob.ConfirmPickup(deliveryJob.AssignedCourier, TestData.Now).ShouldSucceed();
        deliveryJob.PlaceInLocker(Code, TestData.Now).ShouldSucceed();
        deliveryJob.ClearDomainEvents();
        return shipment.Id;
    }

    private Task<CommandResult<DeliveryJob>> CollectAsync(
        ShipmentId shipmentId,
        PickupCode pickupCode
    ) => _scenario.CollectParcels().ExecuteAsync(shipmentId, pickupCode, CancellationToken.None);
}
