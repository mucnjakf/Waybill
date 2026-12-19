extern alias gateway;

using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Yarp.ReverseProxy.Forwarder;

namespace Waybill.Services.Tests.Gateway;

/// <summary>Which service the gateway sends each path to. The services themselves do not run.</summary>
public sealed class GatewayRouteTests : IDisposable
{
    private readonly WebApplicationFactory<gateway::Program> _gateway =
        new WebApplicationFactory<gateway::Program>().WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.AddSingleton<IForwarderHttpClientFactory, EchoingServices>()
            )
        );

    [Theory]
    [InlineData("/api/shipments", "shipments")]
    [InlineData("/api/shipments/1/cancel", "shipments")]
    [InlineData("/api/pricing/quotes", "pricing")]
    [InlineData("/api/billing/payments/1", "billing")]
    [InlineData("/api/delivery/pickup-slots?postalCode=10000", "delivery")]
    [InlineData("/api/tracking/WB1", "tracking")]
    [InlineData("/api/notifications?shipmentId=1", "notifications")]
    public async Task A_path_of_the_public_API_goes_to_its_service(string path, string service)
    {
        using var client = _gateway.CreateClient();

        var forwardedTo = await client.GetStringAsync(path, TestContext.Current.CancellationToken);

        forwardedTo.Should().Be($"http://{service}{path}");
    }

    [Theory]
    [InlineData("/internal/quotes")]
    [InlineData("/internal/pickup-slots/1")]
    [InlineData("/openapi/v1.json")]
    [InlineData("/api/unknown")]
    [InlineData("/notifications")]
    public async Task Nothing_else_is_reachable(string path)
    {
        using var client = _gateway.CreateClient();

        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    public void Dispose() => _gateway.Dispose();

    /// <summary>Answers every forwarded request with the address it was sent to.</summary>
    private sealed class EchoingServices : HttpMessageHandler, IForwarderHttpClientFactory
    {
        public HttpMessageInvoker CreateClient(ForwarderHttpClientContext context) =>
            new(this, disposeHandler: false);

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        ) =>
            Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(request.RequestUri!.ToString()),
                }
            );
    }
}
