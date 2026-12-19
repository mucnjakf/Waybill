using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace Waybill.Services.Tests.Support;

/// <summary>A service as it is deployed, on a PostgreSQL container of its own. No other service runs.</summary>
public abstract class ServiceFactory<TProgram> : WebApplicationFactory<TProgram>, IAsyncLifetime
    where TProgram : class
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:19").Build();

    public virtual async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        _ = Server; // starts the host, which migrates the database
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
        GC.SuppressFinalize(this);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:waybill", _postgres.GetConnectionString());
}
