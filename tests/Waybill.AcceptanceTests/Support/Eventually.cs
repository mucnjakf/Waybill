using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Waybill.AcceptanceTests.Support;

/// <summary>
/// Waits for state that a stage may update asynchronously. In the monolith it is already there when the
/// request returns; in later stages messages may still be on their way, so the suite polls.
/// </summary>
public static class Eventually
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(100);

    extension(WaybillClient client)
    {
        /// <summary>Polls a resource until it exists and satisfies the condition.</summary>
        public async Task<T> EventuallyAsync<T>(
            string path,
            Func<T, bool> condition,
            [CallerArgumentExpression(nameof(condition))] string expectation = ""
        )
            where T : class
        {
            var started = TimeProvider.System.GetTimestamp();
            T? last = null;
            while (TimeProvider.System.GetElapsedTime(started) < Timeout)
            {
                last = await client.FindAsync<T>(path);
                if (last is not null && condition(last))
                {
                    return last;
                }

                await Task.Delay(Interval, TestContext.Current.CancellationToken);
            }

            var observed = last is null
                ? "it was never found"
                : $"it was {JsonSerializer.Serialize(last, WaybillClient.Json)}";
            throw new TimeoutException(
                $"GET {path} did not satisfy {expectation} within {Timeout.TotalSeconds} s: {observed}."
            );
        }
    }
}
