using Waybill.Application.Tests.Support;
using Waybill.Billing.Contracts;
using Waybill.Billing.Domain;
using Waybill.BuildingBlocks.Application.Providers;
using Waybill.SharedKernel;

namespace Waybill.Application.Tests.Billing;

public sealed class VoidPaymentHandlerTests
{
    private static readonly ShipmentId Shipment = ShipmentId.New(TestData.Now);

    private readonly Scenario _scenario = new();

    [Fact]
    public async Task An_authorised_payment_is_voided_once()
    {
        var payment = await AuthorizedPaymentAsync();

        await VoidAsync();
        await VoidAsync();

        payment.Status.Should().Be(PaymentStatus.Voided);
        _scenario.PaymentProvider.Calls.Should().Equal("void AUTH-1");
        _scenario.BillingUnitOfWork.Saves.Should().Be(1);
    }

    [Fact]
    public async Task A_payment_the_provider_fails_to_void_stays_authorised()
    {
        var payment = await AuthorizedPaymentAsync();
        _scenario.PaymentProvider.NextVoid = new ProviderFailure("Timed out");

        await VoidAsync();

        payment.Status.Should().Be(PaymentStatus.Authorized);
    }

    [Fact]
    public async Task A_shipment_without_a_payment_is_left_as_it_is()
    {
        await VoidAsync();

        _scenario.PaymentProvider.Calls.Should().BeEmpty();
        _scenario.BillingUnitOfWork.Saves.Should().Be(0);
    }

    private async Task<Payment> AuthorizedPaymentAsync()
    {
        await _scenario
            .AuthorizePaymentHandler()
            .HandleAsync(new AuthorizePayment(Shipment, Money.Eur(6.00m)), CancellationToken.None);
        _scenario.PaymentProvider.Calls.Clear();
        _scenario.BillingUnitOfWork.Forget();
        return _scenario.Payments.All.Single();
    }

    private Task VoidAsync() =>
        _scenario
            .VoidPaymentHandler()
            .HandleAsync(new VoidPayment(Shipment), CancellationToken.None);
}
