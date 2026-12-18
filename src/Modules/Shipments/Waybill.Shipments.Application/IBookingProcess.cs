namespace Waybill.Shipments.Application;

/// <summary>The booking that goes on after the request, run by the <see cref="BookingSaga"/>.</summary>
public interface IBookingProcess
{
    /// <summary>
    /// Starts the booking once the pending changes are saved. The message is stored with them, in the
    /// same transaction: a saved shipment is always booked, and one that is not saved never is.
    /// </summary>
    Task StartAsync(StartBooking command);
}
