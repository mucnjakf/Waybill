using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Waybill.Domain.Delivery;
using Waybill.Infrastructure.Tests.Support;

namespace Waybill.Infrastructure.Tests.Persistence;

public sealed class MigrationAndSeedingTests(PostgresFixture postgres)
{
    private static readonly int SlotsInWindow =
        TestSystem.PickupDays * DeliveryArea.Count * PickupSlot.WindowStarts.Count;

    [Fact]
    public async Task Starting_migrates_the_database_and_seeds_the_reference_data()
    {
        await using var system = await TestSystem.StartAsync(postgres);

        (await system.QueryAsync(db => db.PickupSlots.CountAsync())).Should().Be(SlotsInWindow);
    }

    [Fact]
    public async Task Starting_again_adds_nothing()
    {
        await using var system = await TestSystem.StartAsync(postgres);

        foreach (var hostedService in system.Services.GetServices<IHostedService>())
        {
            await hostedService.StartAsync(CancellationToken.None);
        }

        (await system.QueryAsync(db => db.PickupSlots.CountAsync())).Should().Be(SlotsInWindow);
    }
}
