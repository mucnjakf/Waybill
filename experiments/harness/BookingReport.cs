namespace Waybill.Harness;

/// <summary>
/// Prints how the trial's bookings ended. O3 answers before the saga finishes, so a booking refused for a reason of the harness, such
/// as a provider the system cannot reach, looks like a success to k6 (seen on the laptop, 21 Dec).
/// </summary>
public static class BookingReport
{
    public static void Print(string results)
    {
        var statuses = File.ReadLines(Path.Combine(results, TrialTelemetry.BookingsFile))
            .Skip(1)
            .Select(row => row.Split(',')[1])
            .CountBy(status => status)
            .OrderBy(status => status.Key, StringComparer.Ordinal);
        Console.WriteLine(
            $"Bookings: {string.Join(", ", statuses.Select(status => $"{status.Value} {status.Key}"))}."
        );
    }
}
