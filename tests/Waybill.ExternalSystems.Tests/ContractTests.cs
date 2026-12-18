using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Waybill.Application.Billing;
using Waybill.BuildingBlocks.Application.Providers;
using Waybill.ExternalSystems.Simulation;
using Waybill.ExternalSystems.Tests.Support;
using Waybill.Notifications.Application;
using Waybill.Notifications.Domain;
using Waybill.SharedKernel;

namespace Waybill.ExternalSystems.Tests;

/// <summary>
/// Waybill's own provider clients against the mock: if either side changes the wire contract, these
/// tests fail.
/// </summary>
public sealed class ContractTests : IAsyncDisposable
{
    private static readonly ShipmentId ShipmentId = ShipmentId.From(
        Guid.Parse("0193f1a2-0000-7000-8000-000000000001")
    );

    private readonly MockFactory _mock = new();

    private readonly ServiceProvider _clients;

    public ContractTests() => _clients = WaybillClients.For(_mock);

    private IPaymentProvider Payments => _clients.GetRequiredService<IPaymentProvider>();

    private INotificationProvider Notifications =>
        _clients.GetRequiredService<INotificationProvider>();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task An_authorisation_is_approved_with_a_reference_derived_from_the_shipment()
    {
        var first = await Payments.AuthorizeAsync(ShipmentId, Money.Eur(25m), Cancellation);
        var again = await Payments.AuthorizeAsync(ShipmentId, Money.Eur(25m), Cancellation);

        first
            .Should()
            .Be(new PaymentAuthorization(new AuthorizationApproved($"AUTH-{ShipmentId.Value:N}")));
        again.Should().Be(first, "authorising is idempotent per shipment");
    }

    [Fact]
    public async Task An_amount_above_the_card_limit_is_declined()
    {
        var result = await Payments.AuthorizeAsync(ShipmentId, Money.Eur(500.01m), Cancellation);

        result
            .Should()
            .Be(
                new PaymentAuthorization(
                    new AuthorizationDeclined("The amount exceeds the card limit.")
                )
            );
    }

    [Fact]
    public async Task Capture_and_void_are_accepted_for_any_issued_reference()
    {
        var reference = $"AUTH-{Guid.NewGuid():N}";

        var capture = await Payments.CaptureAsync(reference, Money.Eur(25m), Cancellation);
        var voiding = await Payments.VoidAsync(reference, Cancellation);

        capture.Should().Be(new ProviderCallResult(new ProviderAccepted()));
        voiding.Should().Be(new ProviderCallResult(new ProviderAccepted()));
    }

    [Fact]
    public async Task A_message_is_accepted_with_a_message_identifier()
    {
        var result = await Notifications.SendAsync(
            new NotificationMessage(
                NotificationChannel.Sms,
                "+385922222222",
                NotificationTemplate.DeliveryAttemptFailed,
                TrackingNumber.From("WB000000000001")
            ),
            Cancellation
        );

        (
            result switch
            {
                MessageAccepted accepted => accepted.ProviderMessageId,
                ProviderFailure failure => failure.Error,
            }
        )
            .Should()
            .MatchRegex("^MSG-[0-9]{12}$");
    }

    [Fact]
    public async Task During_an_outage_the_client_gives_up_after_its_retries()
    {
        await ChangeAsync(SimulatedProviders.Payments, new ProviderBehaviour(0, 1m));

        var result = await Payments.AuthorizeAsync(ShipmentId, Money.Eur(25m), Cancellation);

        (result is ProviderFailure).Should().BeTrue();
    }

    [Fact]
    public async Task When_half_the_requests_fail_the_client_retry_gets_through()
    {
        await ChangeAsync(SimulatedProviders.Notifications, new ProviderBehaviour(0, 0.5m));
        var message = new NotificationMessage(
            NotificationChannel.Email,
            "ana.horvat@example.com",
            NotificationTemplate.BookingConfirmed,
            TrackingNumber.From("WB000000000001")
        );

        List<NotificationDelivery> results = [];
        for (var i = 0; i < 4; i++)
        {
            results.Add(await Notifications.SendAsync(message, Cancellation));
        }

        results
            .Select(result =>
                result switch
                {
                    MessageAccepted => true,
                    ProviderFailure => false,
                }
            )
            .Should()
            .AllBeEquivalentTo(true);
    }

    public async ValueTask DisposeAsync()
    {
        await _clients.DisposeAsync();
        await _mock.DisposeAsync();
    }

    private async Task ChangeAsync(string provider, ProviderBehaviour behaviour)
    {
        using var response = await _mock
            .CreateClient()
            .PutAsJsonAsync($"/control/{provider}", behaviour, Cancellation);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
