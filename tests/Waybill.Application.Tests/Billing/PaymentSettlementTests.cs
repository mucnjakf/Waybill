using Waybill.Application.Common.Providers;
using Waybill.Application.Tests.Support;
using Waybill.Domain.Billing;
using Waybill.Domain.Delivery;
using Waybill.Domain.Delivery.Events;
using Waybill.Domain.Shipments.Events;

namespace Waybill.Application.Tests.Billing;

public sealed class PaymentSettlementTests
{
    private readonly Scenario _scenario = new();

    [Fact]
    public async Task The_payment_is_captured_at_pickup()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();

        await _scenario
            .PaymentSettlement()
            .HandleAsync(
                new ParcelPickedUp(
                    shipment.Id,
                    shipment.TrackingNumber,
                    CourierId.From("C11-1"),
                    TestData.Now
                ),
                CancellationToken.None
            );

        var payment = _scenario.Payments.All.Single();
        payment.Status.Should().Be(PaymentStatus.Captured);
        _scenario.PaymentProvider.Calls.Should().Equal("capture AUTH-1");
        _scenario.UnitOfWork.Saves.Should().Be(1);
    }

    [Fact]
    public async Task A_failed_capture_leaves_the_payment_authorised()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();
        _scenario.PaymentProvider.NextCapture = new ProviderFailure("Timed out");

        await _scenario
            .PaymentSettlement()
            .HandleAsync(
                new ParcelPickedUp(
                    shipment.Id,
                    shipment.TrackingNumber,
                    CourierId.From("C11-1"),
                    TestData.Now
                ),
                CancellationToken.None
            );

        _scenario.Payments.All.Single().Status.Should().Be(PaymentStatus.Authorized);
        _scenario.UnitOfWork.Saves.Should().Be(0);
    }

    [Fact]
    public async Task The_payment_is_voided_when_the_shipment_is_cancelled()
    {
        var shipment = await _scenario.ConfirmedShipmentAsync();

        await _scenario
            .PaymentSettlement()
            .HandleAsync(
                new ShipmentCancelled(shipment.Id, shipment.TrackingNumber, TestData.Now),
                CancellationToken.None
            );

        _scenario.Payments.All.Single().Status.Should().Be(PaymentStatus.Voided);
        _scenario.PaymentProvider.Calls.Should().Equal("void AUTH-1");
    }
}
