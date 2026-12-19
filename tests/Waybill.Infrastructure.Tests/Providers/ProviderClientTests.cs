using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Waybill.Application;
using Waybill.Application.Billing;
using Waybill.Application.Common.Providers;
using Waybill.Application.Notifications;
using Waybill.Domain.Common;
using Waybill.Domain.Notifications;
using Waybill.Infrastructure.Notifications.Providers;
using Waybill.Infrastructure.Providers;
using Waybill.Infrastructure.Providers.Payments;

namespace Waybill.Infrastructure.Tests.Providers;

/// <summary>
/// The provider clients as the infrastructure registers them, resilience included, with the network
/// replaced by a stub. No database is needed.
/// </summary>
public sealed class ProviderClientTests
{
    private static readonly ShipmentId ShipmentId = ShipmentId.From(
        Guid.Parse("0193f1a2-0000-7000-8000-000000000001")
    );

    [Fact]
    public async Task An_approved_authorisation_returns_the_reference()
    {
        var stub = new StubHandler(_ =>
            StubHandler.Json(HttpStatusCode.OK, """{"reference":"AUTH-7"}""")
        );

        var result = await PaymentProvider(stub)
            .AuthorizeAsync(ShipmentId, Money.Eur(12.5m), CancellationToken.None);

        result.Should().Be(new PaymentAuthorization(new AuthorizationApproved("AUTH-7")));
        var request = stub.Requests.Should().ContainSingle().Subject;
        request.Method.Should().Be(HttpMethod.Post);
        request.Path.Should().Be("/payments/authorizations");
        Body<AuthorizationRequest>(request.Body)
            .Should()
            .Be(new AuthorizationRequest(ShipmentId.Value, 12.5m, "EUR"));
    }

    [Fact]
    public async Task A_declined_authorisation_returns_the_reason()
    {
        var stub = new StubHandler(_ =>
            StubHandler.Json(HttpStatusCode.UnprocessableEntity, """{"reason":"Card expired"}""")
        );

        var result = await PaymentProvider(stub)
            .AuthorizeAsync(ShipmentId, Money.Eur(10m), CancellationToken.None);

        result.Should().Be(new PaymentAuthorization(new AuthorizationDeclined("Card expired")));
    }

    [Fact]
    public async Task A_server_error_is_retried_twice_and_then_reported_as_a_provider_failure()
    {
        var stub = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));

        var result = await PaymentProvider(stub)
            .AuthorizeAsync(ShipmentId, Money.Eur(10m), CancellationToken.None);

        IsFailure(result).Should().BeTrue();
        stub.Requests.Should().HaveCount(1 + ProviderResilience.MaxRetryAttempts);
    }

    [Fact]
    public async Task A_transient_error_followed_by_success_succeeds()
    {
        var stub = new StubHandler(
            _ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable),
            _ => StubHandler.Json(HttpStatusCode.OK, """{"reference":"AUTH-8"}""")
        );

        var result = await PaymentProvider(stub)
            .AuthorizeAsync(ShipmentId, Money.Eur(10m), CancellationToken.None);

        result.Should().Be(new PaymentAuthorization(new AuthorizationApproved("AUTH-8")));
    }

    [Fact]
    public async Task A_connection_error_is_a_provider_failure()
    {
        var stub = new StubHandler(_ => throw new HttpRequestException("Connection refused"));

        var result = await PaymentProvider(stub).VoidAsync("AUTH-1", CancellationToken.None);

        (result is ProviderFailure).Should().BeTrue();
    }

    [Fact]
    public async Task Capture_and_void_post_to_the_authorisation()
    {
        var stub = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.NoContent));
        var provider = PaymentProvider(stub);

        var capture = await provider.CaptureAsync("AUTH 1", Money.Eur(10m), CancellationToken.None);
        var voiding = await provider.VoidAsync("AUTH 1", CancellationToken.None);

        (capture is ProviderAccepted).Should().BeTrue();
        (voiding is ProviderAccepted).Should().BeTrue();
        stub.Requests.Select(r => r.Path)
            .Should()
            .Equal(
                "/payments/authorizations/AUTH%201/capture",
                "/payments/authorizations/AUTH%201/void"
            );
    }

    [Fact]
    public async Task A_cancellation_by_the_caller_propagates()
    {
        var stub = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.NoContent));
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var act = () => PaymentProvider(stub).VoidAsync("AUTH-1", cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task An_accepted_message_returns_the_provider_message_id()
    {
        var stub = new StubHandler(_ =>
            StubHandler.Json(HttpStatusCode.Accepted, """{"messageId":"MSG-3"}""")
        );
        var message = new NotificationMessage(
            NotificationChannel.Sms,
            "+385922222222",
            NotificationTemplate.DeliveryAttemptFailed,
            TrackingNumber.From("WB000000000001")
        );

        var result = await NotificationProvider(stub).SendAsync(message, CancellationToken.None);

        result.Should().Be(new NotificationDelivery(new MessageAccepted("MSG-3")));
        Body<MessageRequest>(stub.Requests.Should().ContainSingle().Subject.Body)
            .Should()
            .Be(
                new MessageRequest(
                    "Sms",
                    "+385922222222",
                    "DeliveryAttemptFailed",
                    "WB000000000001"
                )
            );
    }

    [Fact]
    public async Task A_message_with_an_empty_answer_is_a_provider_failure()
    {
        var stub = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.Accepted));

        var result = await NotificationProvider(stub)
            .SendAsync(
                new NotificationMessage(
                    NotificationChannel.Email,
                    "ana.horvat@example.com",
                    NotificationTemplate.BookingConfirmed,
                    TrackingNumber.From("WB000000000001")
                ),
                CancellationToken.None
            );

        (result is ProviderFailure).Should().BeTrue();
    }

    private static T? Body<T>(string? json) =>
        JsonSerializer.Deserialize<T>(json ?? "null", JsonSerializerOptions.Web);

    private static bool IsFailure(PaymentAuthorization authorization) =>
        authorization switch
        {
            AuthorizationApproved or AuthorizationDeclined => false,
            ProviderFailure => true,
        };

    private static IPaymentProvider PaymentProvider(StubHandler stub) =>
        Services(PaymentProviderClient.Section, stub).GetRequiredService<IPaymentProvider>();

    private static INotificationProvider NotificationProvider(StubHandler stub) =>
        Services(NotificationProviderClient.Section, stub)
            .GetRequiredService<INotificationProvider>();

    private static ServiceProvider Services(string clientName, StubHandler stub)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:waybill"] = "Host=unused",
                    ["ConnectionStrings:rabbitmq"] = "amqp://unused",
                    ["Waybill:PickupSlots:FirstDate"] = "2027-01-04",
                    ["Waybill:PickupSlots:Days"] = "1",
                    ["Waybill:PaymentProvider:BaseAddress"] = "http://payments.test",
                    ["Waybill:NotificationProvider:BaseAddress"] = "http://notifications.test",
                }
            )
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure(configuration, typeof(ProviderClientTests).Assembly);
        services.AddProviderClient<INotificationProvider, NotificationProviderClient>(
            NotificationProviderClient.Section
        );
        services.AddHttpClient(clientName).ConfigurePrimaryHttpMessageHandler(() => stub);
        return services.BuildServiceProvider();
    }
}
