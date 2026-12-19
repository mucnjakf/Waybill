using System.Net.Http.Headers;
using System.Text;
using DotNet.Testcontainers.Builders;
using Testcontainers.RabbitMq;

[assembly: AssemblyFixture(typeof(Waybill.Infrastructure.Tests.Support.RabbitMqFixture))]

namespace Waybill.Infrastructure.Tests.Support;

/// <summary>
/// One RabbitMQ server for the test run. Each system under test gets a virtual host of its own, so
/// that it receives no messages of another test.
/// </summary>
public sealed class RabbitMqFixture : IAsyncLifetime
{
    private const ushort ManagementPort = 15672;

    private readonly RabbitMqContainer _container = new RabbitMqBuilder("rabbitmq:4.4")
        .WithResourceMapping(
            "[rabbitmq_management]."u8.ToArray(),
            FilePath.Of("/etc/rabbitmq/enabled_plugins")
        )
        .WithPortBinding(ManagementPort, assignRandomHostPort: true)
        .Build();

    private readonly HttpClient _management = new();

    /// <returns>The connection string of a new virtual host.</returns>
    public async Task<string> NewVirtualHostAsync()
    {
        var name = $"{Guid.NewGuid():N}";
        using var response = await _management.PutAsync($"api/vhosts/{name}", content: null);
        response.EnsureSuccessStatusCode();
        return new UriBuilder(_container.GetConnectionString()) { Path = name }.Uri.ToString();
    }

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        var broker = new Uri(_container.GetConnectionString());
        _management.BaseAddress = new UriBuilder(
            Uri.UriSchemeHttp,
            broker.Host,
            _container.GetMappedPublicPort(ManagementPort)
        ).Uri;
        _management.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes(Uri.UnescapeDataString(broker.UserInfo)))
        );
    }

    public ValueTask DisposeAsync()
    {
        _management.Dispose();
        return _container.DisposeAsync();
    }
}
