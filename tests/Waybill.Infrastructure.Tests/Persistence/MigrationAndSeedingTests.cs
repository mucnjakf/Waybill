using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Waybill.Delivery.Domain;
using Waybill.Infrastructure.Tests.Support;
using Waybill.Pricing.Domain;

namespace Waybill.Infrastructure.Tests.Persistence;

public sealed class MigrationAndSeedingTests(PostgresFixture postgres)
{
    private static readonly int SlotsInWindow =
        TestSystem.PickupDays * DeliveryArea.Count * PickupSlot.WindowStarts.Count;

    [Fact]
    public async Task Starting_migrates_the_database_and_seeds_the_reference_data()
    {
        await using var system = await TestSystem.StartAsync(postgres);

        (await system.QueryPricingAsync(db => db.Tariffs.CountAsync()))
            .Should()
            .Be(TariffCatalog.Default().Count);
        (await system.QueryDeliveryAsync(db => db.PickupSlots.CountAsync()))
            .Should()
            .Be(SlotsInWindow);
    }

    [Fact]
    public async Task Starting_again_adds_nothing()
    {
        await using var system = await TestSystem.StartAsync(postgres);

        foreach (var hostedService in system.Services.GetServices<IHostedService>())
        {
            await hostedService.StartAsync(CancellationToken.None);
        }

        (await system.QueryPricingAsync(db => db.Tariffs.CountAsync()))
            .Should()
            .Be(TariffCatalog.Default().Count);
        (await system.QueryDeliveryAsync(db => db.PickupSlots.CountAsync()))
            .Should()
            .Be(SlotsInWindow);
    }

    [Fact]
    public async Task The_seeded_tariffs_are_the_reference_table()
    {
        await using var system = await TestSystem.StartAsync(postgres);

        var stored = await system.QueryPricingAsync(db =>
            db.Tariffs.OrderBy(t => t.Id).ToListAsync()
        );

        stored
            .Should()
            .BeEquivalentTo(TariffCatalog.Default(), options => options.WithStrictOrdering());
    }
}
