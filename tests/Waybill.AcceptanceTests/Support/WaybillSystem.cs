using Aspire.Hosting;
using Aspire.Hosting.Testing;

[assembly: AssemblyFixture(typeof(Waybill.AcceptanceTests.Support.WaybillSystem))]

namespace Waybill.AcceptanceTests.Support;

/// <summary>
/// The whole system, started once for the suite. By default the AppHost starts every resource in
/// containers and processes; with <c>WAYBILL_GATEWAY_URL</c> set the suite instead runs against a
/// system that is already running, such as the Docker Compose deployment used for measurement.
/// </summary>
public sealed class WaybillSystem : IAsyncLifetime
{
    public const string GatewayUrlVariable = "WAYBILL_GATEWAY_URL";

    private const string Gateway = "gateway";

    private static readonly TimeSpan StartupTimeout = TimeSpan.FromMinutes(3);

    private DistributedApplication? _application;

    private HttpClient? _gateway;

    /// <summary>A client of the public API, which is reached only through the gateway.</summary>
    public WaybillClient CreateClient() =>
        new(_gateway ?? throw new InvalidOperationException("The system has not been started."));

    public async ValueTask InitializeAsync()
    {
        if (Environment.GetEnvironmentVariable(GatewayUrlVariable) is { Length: > 0 } url)
        {
            _gateway = new HttpClient { BaseAddress = new Uri(url) };
            return;
        }

        using var startup = new CancellationTokenSource(StartupTimeout);
        var builder =
            await DistributedApplicationTestingBuilder.CreateAsync<Projects.Waybill_AppHost>(
                startup.Token
            );
        _application = await builder.BuildAsync(startup.Token);
        await _application.StartAsync(startup.Token);
        await _application.ResourceNotifications.WaitForResourceHealthyAsync(
            Gateway,
            startup.Token
        );
        _gateway = _application.CreateHttpClient(Gateway);
    }

    public async ValueTask DisposeAsync()
    {
        _gateway?.Dispose();
        if (_application is not null)
        {
            await _application.DisposeAsync();
        }
    }
}
