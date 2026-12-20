using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Waybill.BuildingBlocks.Application;
using Waybill.BuildingBlocks.Infrastructure;
using Waybill.BuildingBlocks.Infrastructure.Providers;
using Waybill.Pricing.Contracts;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;
using Waybill.Shipments.Infrastructure;
using Waybill.Shipments.Infrastructure.Modules;

namespace Waybill.Infrastructure.Tests.Providers;

/// <summary>
/// The client of the Pricing service as the Shipments module registers it, resilience included, with
/// the network replaced by a stub.
/// </summary>
public sealed class PricingClientTests
{
    private static readonly QuoteShipment Request = new(
        new RoutePoint("10000", "HR"),
        new RoutePoint("21000", "HR"),
        ServiceLevel.Express,
        [new ParcelMeasurements(2.5m, 30, 20, 10)],
        ToLocker: true
    );

    [Fact]
    public async Task A_quote_returns_the_price()
    {
        var stub = new StubHandler(_ =>
            StubHandler.Json(HttpStatusCode.OK, """{"amount":12.50,"currency":"Eur"}""")
        );

        var result = await Pricing(stub).QuoteAsync(Request, CancellationToken.None);

        result.Should().Be(new Result<Money>(Money.Eur(12.5m)));
        stub.Requests.Should()
            .Equal(
                (
                    HttpMethod.Post,
                    "/internal/quotes",
                    """{"from":{"postalCode":"10000","country":"HR"},"to":{"postalCode":"21000","country":"HR"},"serviceLevel":"Express","parcels":[{"weightKg":2.5,"lengthCm":30,"widthCm":20,"heightCm":10}],"toLocker":true}"""
                )
            );
    }

    [Fact]
    public async Task A_refusal_returns_the_reason()
    {
        var stub = new StubHandler(_ =>
            StubHandler.Json(HttpStatusCode.UnprocessableEntity, """{"detail":"No tariff"}""")
        );

        var result = await Pricing(stub).QuoteAsync(Request, CancellationToken.None);

        result.Should().Be(new Result<Money>(new RuleViolation("No tariff")));
        stub.Requests.Should().ContainSingle("a refusal is an answer");
    }

    [Fact]
    public async Task A_transient_error_followed_by_a_quote_succeeds()
    {
        var stub = new StubHandler(
            _ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable),
            _ => StubHandler.Json(HttpStatusCode.OK, """{"amount":6.00,"currency":"Eur"}""")
        );

        var result = await Pricing(stub).QuoteAsync(Request, CancellationToken.None);

        result.Should().Be(new Result<Money>(Money.Eur(6m)));
    }

    [Fact]
    public async Task A_service_that_refuses_connections_is_unavailable_after_two_retries()
    {
        var stub = new StubHandler(_ => throw new HttpRequestException("Connection refused"));

        var act = () => Pricing(stub).QuoteAsync(Request, CancellationToken.None);

        await act.Should().ThrowAsync<ServiceUnavailableException>();
        stub.Requests.Should().HaveCount(1 + ProviderResilience.MaxRetryAttempts);
    }

    [Fact]
    public async Task A_service_that_does_not_answer_is_unavailable_within_the_total_timeout()
    {
        using var silent = new SilentHandler();

        var act = () => Pricing(silent).QuoteAsync(Request, CancellationToken.None);

        (
            await act.Should().ThrowAsync<ServiceUnavailableException>()
        ).WithInnerException<Exception>();
        silent.Requests.Should().BeGreaterThan(1, "a slow attempt is cut off and repeated");
        silent.Elapsed.Should().BeLessThan(ProviderResilience.TotalTimeout * 1.5);
    }

    [Fact]
    public async Task An_empty_answer_counts_as_unavailable()
    {
        var stub = new StubHandler(_ => StubHandler.Json(HttpStatusCode.OK, "null"));

        var act = () => Pricing(stub).QuoteAsync(Request, CancellationToken.None);

        await act.Should().ThrowAsync<ServiceUnavailableException>();
    }

    [Fact]
    public async Task A_cancellation_by_the_caller_propagates()
    {
        var stub = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK));
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var act = () => Pricing(stub).QuoteAsync(Request, cancellation.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    private static IPricing Pricing(HttpMessageHandler network)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:waybill"] = "Host=unused",
                    ["Waybill:Pricing:BaseAddress"] = "http://pricing.test",
                }
            )
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddShipmentsModule(configuration);
        services.AddHostInfrastructure();
        services
            .AddHttpClient(PricingClient.Section)
            .ConfigurePrimaryHttpMessageHandler(() => network);
        return services.BuildServiceProvider().GetRequiredService<IPricing>();
    }
}
