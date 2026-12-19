using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Waybill.BuildingBlocks.Infrastructure.Persistence;
using Waybill.Shipments.Infrastructure.Persistence;
using Wolverine.Runtime;

namespace Waybill.Services.Tests.Shipments;

/// <summary>The order in which the host starts its services, which is the order of registration.</summary>
public sealed class HostStartTests(ShipmentsServiceFactory service)
{
    /// <summary>
    /// The messaging may deliver an event kept from the last run as soon as it starts, so the schema
    /// must be ready by then.
    /// </summary>
    [Fact]
    public void The_messaging_starts_after_the_migration()
    {
        var started = service
            .Services.GetServices<IHostedService>()
            .Select(service =>
                service is IWolverineRuntime ? typeof(IWolverineRuntime) : service.GetType()
            )
            .ToList();

        started
            .Should()
            .ContainInOrder(
                typeof(DatabaseMigrator<ShipmentsDbContext>),
                typeof(IWolverineRuntime)
            );
    }
}
