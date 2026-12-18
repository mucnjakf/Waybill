using Waybill.Shipments.Application;
using Wolverine.EntityFrameworkCore;

namespace Waybill.Shipments.Infrastructure.Persistence;

/// <summary>
/// Adds the start of a booking to the outbox that <see cref="ShipmentsUnitOfWork"/> saves through.
/// </summary>
internal sealed class BookingProcess(IDbContextOutbox<ShipmentsDbContext> outbox) : IBookingProcess
{
    public Task StartAsync(StartBooking command) => outbox.SendAsync(command).AsTask();
}
