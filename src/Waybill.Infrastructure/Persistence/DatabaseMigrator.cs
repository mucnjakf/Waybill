using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Waybill.Infrastructure.Persistence;

/// <summary>
/// Brings the database up to date before the application serves requests: applies the migrations
/// and seeds the reference data (<see cref="Seeding.DatabaseSeeder"/>, run by EF Core's seeding
/// hook). EF Core holds a database lock for both, so replicas that start together do not race.
/// </summary>
internal sealed class DatabaseMigrator(IServiceScopeFactory scopeFactory) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        await scope
            .ServiceProvider.GetRequiredService<WaybillDbContext>()
            .Database.MigrateAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
