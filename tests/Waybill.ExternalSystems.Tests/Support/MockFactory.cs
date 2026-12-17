using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Waybill.ExternalSystems.Tests.Support;

/// <summary>The external-systems mock in process, without latency, so tests run fast.</summary>
internal sealed class MockFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ExternalSystems:payments:LatencyMs", "0");
        builder.UseSetting("ExternalSystems:notifications:LatencyMs", "0");
    }
}
