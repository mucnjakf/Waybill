using Npgsql;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(Waybill.Infrastructure.Tests.Support.PostgresFixture))]

namespace Waybill.Infrastructure.Tests.Support;

/// <summary>
/// One PostgreSQL server for the test run, the same major version as in every stage. Each test gets
/// a database of its own, created by the migrations.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    /// <summary>
    /// Every database has a connection pool of its own, whose idle connections outlive the test. All
    /// tests together come close to the server's default of 100, and exceed it on a busy machine.
    /// </summary>
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:19")
        .WithCommand("-c", "max_connections=500")
        .Build();

    public string NewDatabase() =>
        new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
        {
            Database = $"waybill_{Guid.NewGuid():N}",
        }.ConnectionString;

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public ValueTask DisposeAsync() => _container.DisposeAsync();
}
