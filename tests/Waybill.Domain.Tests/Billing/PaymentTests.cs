using Waybill.Domain.Billing;
using Waybill.Domain.Billing.Events;
using Waybill.Domain.Common;
using Waybill.Domain.Tests.Support;

namespace Waybill.Domain.Tests.Billing;

public sealed class PaymentTests
{
    private static Payment AuthorizedPayment() =>
        Payment.Authorized(
            ShipmentId.New(TestData.Now),
            Money.Eur(9.90m),
            "auth-123",
            TestData.Now
        );

    [Fact]
    public void An_authorized_payment_can_be_captured_once()
    {
        var payment = AuthorizedPayment();

        var captured = payment.Capture(TestData.Now).ShouldSucceed();

        captured
            .Should()
            .Be(new PaymentCaptured(payment.Id, payment.ShipmentId, payment.Amount, TestData.Now));
        payment.Status.Should().Be(PaymentStatus.Captured);
        payment.Capture(TestData.Now).ShouldBeRefused();
    }

    [Fact]
    public void An_authorized_payment_can_be_voided()
    {
        var payment = AuthorizedPayment();

        payment.Void(TestData.Now).ShouldSucceed();

        payment.Status.Should().Be(PaymentStatus.Voided);
        payment.VoidedAt.Should().Be(TestData.Now);
    }

    [Fact]
    public void A_captured_payment_cannot_be_voided()
    {
        var payment = AuthorizedPayment();
        payment.Capture(TestData.Now).ShouldSucceed();

        payment.Void(TestData.Now).ShouldBeRefused();

        payment.Status.Should().Be(PaymentStatus.Captured);
    }

    [Fact]
    public void A_declined_payment_keeps_its_reason_and_cannot_be_captured()
    {
        var payment = Payment.Declined(
            ShipmentId.New(TestData.Now),
            Money.Eur(9.90m),
            "Card declined",
            TestData.Now
        );

        payment.Status.Should().Be(PaymentStatus.Declined);
        payment.DeclineReason.Should().Be("Card declined");
        payment.ProviderReference.Should().BeNull();
        payment.Capture(TestData.Now).ShouldBeRefused();
    }
}
