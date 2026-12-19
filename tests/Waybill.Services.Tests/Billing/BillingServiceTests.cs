using System.Net;
using System.Text.Json;
using Waybill.Billing.Api;
using Waybill.Billing.Contracts;
using Waybill.Billing.Domain;
using Waybill.BuildingBlocks.Api;
using Waybill.Delivery.Contracts;
using Waybill.Services.Tests.Support;
using Waybill.SharedKernel;
using Waybill.Shipments.Contracts;

namespace Waybill.Services.Tests.Billing;

/// <summary>
/// The service on its own: it is asked over the broker, as the booking saga asks, and its decisions
/// are read from the queues the saga listens to.
/// </summary>
public sealed class BillingServiceTests(BillingServiceFactory service)
{
    private static readonly DateTimeOffset Now = new(2027, 1, 4, 9, 0, 0, TimeSpan.Zero);

    private static readonly Money Price = Money.Eur(6.05m);

    private readonly HttpClient _client = service.CreateClient();

    private readonly ShipmentId _shipmentId = ShipmentId.New(Now);

    private readonly TrackingNumber _trackingNumber = TrackingNumber.New();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_requested_payment_is_authorised_and_answered()
    {
        await service.SendAsync(new AuthorizePayment(_shipmentId, Price));

        await service.AnswerAsync<PaymentAuthorized>(_shipmentId);
        var payment = await PaymentAsync(PaymentStatus.Authorized);
        payment.ShipmentId.Should().Be(_shipmentId.Value);
        payment.Amount.Should().Be(new MoneyDto(6.05m, "EUR"));
    }

    [Fact]
    public async Task A_declined_payment_is_kept_and_answered_with_the_reason()
    {
        await service.SendAsync(
            new AuthorizePayment(_shipmentId, Money.Eur(FakePaymentProvider.DeclinedAmount))
        );

        var answer = await service.AnswerAsync<PaymentRefused>(_shipmentId);
        answer.GetProperty("reason").GetString().Should().Be("Card expired");
        (await PaymentAsync(PaymentStatus.Declined)).DeclineReason.Should().Be("Card expired");
    }

    [Fact]
    public async Task A_request_sent_again_gets_the_same_decision_about_the_same_payment()
    {
        await service.SendAsync(new AuthorizePayment(_shipmentId, Price));
        await service.AnswerAsync<PaymentAuthorized>(_shipmentId);
        var payment = await PaymentAsync(PaymentStatus.Authorized);

        await service.SendAsync(new AuthorizePayment(_shipmentId, Price));

        await service.AnswerAsync<PaymentAuthorized>(_shipmentId);
        (await PaymentAsync(PaymentStatus.Authorized)).Should().Be(payment);
    }

    [Fact]
    public async Task The_payment_of_a_booking_that_fails_is_released_on_request()
    {
        await AuthorizedAsync();

        await service.SendAsync(new VoidPayment(_shipmentId));

        (await PaymentAsync(PaymentStatus.Voided)).VoidedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task The_payment_is_captured_when_the_parcel_is_picked_up()
    {
        await AuthorizedAsync();

        await service.PublishAsync(new ParcelPickedUp(_shipmentId, _trackingNumber, "C11-1", Now));

        (await PaymentAsync(PaymentStatus.Captured)).CapturedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task The_payment_is_released_when_the_shipment_is_cancelled()
    {
        await AuthorizedAsync();

        await service.PublishAsync(new ShipmentCancelled(_shipmentId, _trackingNumber, Now));

        (await PaymentAsync(PaymentStatus.Voided)).VoidedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task An_unknown_payment_is_404()
    {
        using var response = await _client.GetAsync(
            $"/api/billing/payments/{Guid.NewGuid()}",
            Cancellation
        );

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task The_document_describes_the_operation_of_the_service()
    {
        using var document = JsonDocument.Parse(
            await _client.GetStringAsync("/openapi/v1.json", Cancellation)
        );

        document
            .RootElement.GetProperty("paths")
            .EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject())
            .Select(operation => operation.Value.GetProperty("operationId").GetString())
            .Should()
            .Equal("GetPayment");
    }

    private async Task AuthorizedAsync()
    {
        await service.SendAsync(new AuthorizePayment(_shipmentId, Price));
        await PaymentAsync(PaymentStatus.Authorized);
    }

    private Task<PaymentResponse> PaymentAsync(PaymentStatus status) =>
        _client.EventuallyAsync<PaymentResponse>(
            $"/api/billing/payments/{_shipmentId.Value}",
            payment => payment.Status == status
        );
}
