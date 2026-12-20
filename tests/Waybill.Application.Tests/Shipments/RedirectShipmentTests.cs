using Waybill.Application.Tests.Support;
using Waybill.Delivery.Domain;
using Waybill.SharedKernel;
using Waybill.Shipments.Domain;
using Waybill.Shipments.Domain.Events;

namespace Waybill.Application.Tests.Shipments;

public sealed class RedirectShipmentTests
{
    private static readonly Address NewAddress = new(
        "Kapucinska 5",
        "Osijek",
        PostalCode.From("31000"),
        CountryCode.From("HR")
    );

    private readonly Scenario _scenario = new();

    [Fact]
    public async Task Redirecting_changes_the_address_and_the_delivery_area()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();

        var redirected = (await RedirectAsync(shipment.Id)).ShouldSucceed();

        redirected.Recipient.Should().Be(TestData.Recipient with { Address = NewAddress });
        redirected
            .DomainEvents.Should()
            .ContainSingle()
            .Which.Should()
            .BeOfType<ShipmentRedirected>();
        _scenario
            .DeliveryJobs.All.Single()
            .DeliveryArea.Should()
            .Be(DeliveryArea.For(NewAddress.PostalCode));
        _scenario.DeliveryUnitOfWork.Saves.Should().Be(1);
        _scenario.ShipmentsUnitOfWork.Saves.Should().Be(1);
    }

    [Fact]
    public async Task An_unknown_shipment_is_not_found() =>
        (await RedirectAsync(ShipmentId.New(TestData.Now))).ShouldBeNotFound();

    [Fact]
    public async Task A_shipment_that_has_been_picked_up_cannot_be_redirected()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();
        shipment.MarkPickedUp(TestData.Now);

        (await RedirectAsync(shipment.Id)).ShouldBeRefused();

        _scenario
            .DeliveryJobs.All.Single()
            .DeliveryArea.Should()
            .Be(DeliveryArea.For(TestData.Recipient.Address.PostalCode), "Delivery is not asked");
    }

    [Fact]
    public async Task A_delivery_that_has_started_refuses_the_redirect_and_nothing_is_saved()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();
        var deliveryJob = _scenario.DeliveryJobs.All.Single();
        deliveryJob.ConfirmPickup(deliveryJob.AssignedCourier, TestData.Now).ShouldSucceed();

        (await RedirectAsync(shipment.Id)).ShouldBeRefused();

        _scenario.DeliveryUnitOfWork.Saves.Should().Be(0);
        _scenario.ShipmentsUnitOfWork.Saves.Should().Be(0);
    }

    private Task<CommandResult<Shipment>> RedirectAsync(ShipmentId shipmentId) =>
        _scenario.RedirectShipment().ExecuteAsync(shipmentId, NewAddress, CancellationToken.None);
}
