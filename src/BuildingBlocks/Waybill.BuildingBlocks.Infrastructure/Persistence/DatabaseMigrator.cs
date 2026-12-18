using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Waybill.BuildingBlocks.Infrastructure.Persistence;

/// <summary>
/// Brings a module's schema up to date before the application serves requests: applies its
/// migrations and runs its seeding, if it configures any. EF Core holds a database lock for both,
/// so replicas that start together do not race. The migrators run in the order the modules are
/// registered.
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
