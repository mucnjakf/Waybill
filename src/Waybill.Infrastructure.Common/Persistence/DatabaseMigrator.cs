using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Waybill.Infrastructure.Persistence;

/// <summary>
/// Brings the database up to date before the application serves requests: applies the migrations
/// and seeds the reference data (run by EF Core's seeding hook). EF Core holds a database lock for both, so replicas that start together do not race.
/// </summary>
public sealed class DatabaseMigrator<TContext>(IServiceScopeFactory scopeFactory) : IHostedService
    where TContext : DbContext
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        await scope
            .ServiceProvider.GetRequiredService<TContext>()
            .Database.MigrateAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
