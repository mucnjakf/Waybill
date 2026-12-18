using Waybill.Application.Tests.Support;
using Waybill.Billing.Application;
using Waybill.Billing.Contracts;
using Waybill.Billing.Domain;
using Waybill.BuildingBlocks.Application.Providers;
using Waybill.SharedKernel;

namespace Waybill.Application.Tests.Billing;

public sealed class AuthorizePaymentHandlerTests
{
    private static readonly AuthorizePayment Request = new(
        ShipmentId.New(TestData.Now),
        Money.Eur(6.00m)
    );

    private readonly Scenario _scenario = new();

    [Fact]
    public async Task An_approved_payment_is_saved_as_authorised()
    {
        (await HandleAsync()).Should().Be(new PaymentAuthorized(Request.ShipmentId));

        var payment = _scenario.Payments.All.Should().ContainSingle().Subject;
        payment.Status.Should().Be(PaymentStatus.Authorized);
        payment.Amount.Should().Be(Request.Amount);
        _scenario.BillingUnitOfWork.Saves.Should().Be(1);
    }

    [Fact]
    public async Task A_declined_payment_is_saved_and_refused_with_the_reason()
    {
        _scenario.PaymentProvider.NextAuthorization = new AuthorizationDeclined("Card expired");

        (await HandleAsync()).Should().Be(new PaymentRefused(Request.ShipmentId, "Card expired"));

        _scenario
            .Payments.All.Should()
            .ContainSingle()
            .Which.Status.Should()
            .Be(PaymentStatus.Declined);
        _scenario.BillingUnitOfWork.Saves.Should().Be(1);
    }

    [Fact]
    public async Task An_unavailable_provider_refuses_without_a_payment()
    {
        _scenario.PaymentProvider.NextAuthorization = new ProviderFailure("Timed out");

        (await HandleAsync())
            .Should()
            .Be(new PaymentRefused(Request.ShipmentId, PaymentAuthorizer.ProviderUnavailable));

        _scenario.Payments.All.Should().BeEmpty();
    }

    [Fact]
    public async Task A_repeated_request_repeats_the_authorisation_without_the_provider()
    {
        await HandleAsync();
        _scenario.PaymentProvider.Calls.Clear();

        (await HandleAsync()).Should().Be(new PaymentAuthorized(Request.ShipmentId));

        _scenario.Payments.All.Should().ContainSingle();
        _scenario.PaymentProvider.Calls.Should().BeEmpty();
    }

    [Fact]
    public async Task A_repeated_request_repeats_the_refusal()
    {
        _scenario.PaymentProvider.NextAuthorization = new AuthorizationDeclined("Card expired");
        await HandleAsync();

        (await HandleAsync()).Should().Be(new PaymentRefused(Request.ShipmentId, "Card expired"));

        _scenario.Payments.All.Should().ContainSingle();
    }

    [Fact]
    public async Task A_released_payment_is_not_authorised_again()
    {
        await HandleAsync();
        _scenario.Payments.All.Single().Void(TestData.Now).ShouldSucceed();

        (await HandleAsync())
            .Should()
            .Be(new PaymentRefused(Request.ShipmentId, AuthorizePaymentHandler.PaymentReleased));
    }

    private Task<IPaymentDecision> HandleAsync() =>
        _scenario.AuthorizePaymentHandler().HandleAsync(Request, CancellationToken.None);
}
