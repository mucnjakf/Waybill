using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Waybill.Application.Common;
using Waybill.Application.Delivery;
using Waybill.Domain.Delivery;
using Waybill.Infrastructure.Tests.Support;

namespace Waybill.Infrastructure.Tests.Persistence;

public sealed class PickupSlotReservationTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Reservations_count_up_until_the_slot_is_full()
    {
        await using var system = await TestSystem.StartAsync(postgres, slotCapacity: 2);
        var slot = await RoundTripTests.FirstSenderSlotAsync(system);

        List<SlotReservation> reservations = [];
        for (var i = 0; i < 3; i++)
        {
            reservations.Add(await ReserveAsync(system, slot.Id));
        }

        reservations.Select(Sequence).Should().Equal(1, 2, null);
        (await ReservedAsync(system, slot.Id)).Should().Be(2);
    }

    [Fact]
    public async Task Concurrent_reservations_never_exceed_the_capacity()
    {
        const int capacity = 10;
        await using var system = await TestSystem.StartAsync(postgres, slotCapacity: capacity);
        var slot = await RoundTripTests.FirstSenderSlotAsync(system);

        var reservations = await Task.WhenAll(
            Enumerable.Range(0, 25).Select(_ => Task.Run(() => ReserveAsync(system, slot.Id)))
        );

        reservations
            .Select(Sequence)
            .OfType<int>()
            .Should()
            .BeEquivalentTo(Enumerable.Range(1, capacity));
        (await ReservedAsync(system, slot.Id)).Should().Be(capacity);
    }

    [Fact]
    public async Task Releasing_gives_a_pickup_back_but_never_goes_below_zero()
    {
        await using var system = await TestSystem.StartAsync(postgres);
        var slot = await RoundTripTests.FirstSenderSlotAsync(system);
        await ReserveAsync(system, slot.Id);

        await ReleaseAsync(system, slot.Id);
        await ReleaseAsync(system, slot.Id);

        (await ReservedAsync(system, slot.Id)).Should().Be(0);
    }

    [Fact]
    public async Task A_reservation_in_a_rolled_back_transaction_does_not_count()
    {
        await using var system = await TestSystem.StartAsync(postgres);
        var slot = await RoundTripTests.FirstSenderSlotAsync(system);

        await system.InScopeAsync(async provider =>
        {
            await using var transaction = await provider
                .GetRequiredService<IUnitOfWork>()
                .BeginTransactionAsync(CancellationToken.None);
            await provider
                .GetRequiredService<IPickupSlotRepository>()
                .TryReserveAsync(slot.Id, CancellationToken.None);
        });

        (await ReservedAsync(system, slot.Id)).Should().Be(0);
    }

    /// <summary>The position of a reserved pickup, or <see langword="null"/> when the slot was full.</summary>
    private static int? Sequence(SlotReservation reservation) =>
        reservation switch
        {
            SlotReserved reserved => reserved.Sequence,
            SlotFull => null,
        };

    private static Task<SlotReservation> ReserveAsync(TestSystem system, PickupSlotId slotId) =>
        system.InScopeAsync(provider =>
            provider
                .GetRequiredService<IPickupSlotRepository>()
                .TryReserveAsync(slotId, CancellationToken.None)
        );

    private static Task ReleaseAsync(TestSystem system, PickupSlotId slotId) =>
        system.InScopeAsync(provider =>
            provider
                .GetRequiredService<IPickupSlotRepository>()
                .ReleaseAsync(slotId, CancellationToken.None)
        );

    private static Task<int> ReservedAsync(TestSystem system, PickupSlotId slotId) =>
        system.QueryAsync(db =>
            db.PickupSlots.Where(s => s.Id == slotId).Select(s => s.Reserved).SingleAsync()
        );
}
