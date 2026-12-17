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
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:19").Build();

    public string NewDatabase() =>
        new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
        {
            Database = $"waybill_{Guid.NewGuid():N}",
        }.ConnectionString;

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public ValueTask DisposeAsync() => _container.DisposeAsync();
}
