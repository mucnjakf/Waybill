using Waybill.Shipments.Application;

namespace Waybill.Application.Tests.Fakes;

/// <summary>Records the bookings that were started, without running them.</summary>
internal sealed class FakeBookingProcess : IBookingProcess
{
    public List<StartBooking> Started { get; } = [];

    public Task StartAsync(StartBooking command)
    {
        Started.Add(command);
        return Task.CompletedTask;
    }
}
