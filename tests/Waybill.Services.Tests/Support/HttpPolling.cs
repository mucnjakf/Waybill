using System.Net;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Waybill.Services.Tests.Support;

/// <summary>Reads a service's JSON, and waits for state that an event consumer updates.</summary>
internal static class HttpPolling
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>
    /// Long enough for an event that is delivered again after the first delay, and for the connections
    /// to the broker to be opened again after an outage.
    /// </summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    public static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(50);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    extension(HttpClient http)
    {
        /// <summary>Reads a resource until it exists and satisfies the condition.</summary>
        public async Task<T> EventuallyAsync<T>(
            string path,
            Func<T, bool> condition,
            [CallerArgumentExpression(nameof(condition))] string expectation = ""
        )
        {
            var started = TimeProvider.System.GetTimestamp();
            while (true)
            {
                using var response = await http.GetAsync(path, Cancellation);
                var current =
                    response.StatusCode == HttpStatusCode.NotFound
                        ? default
                        : await response
                            .EnsureSuccessStatusCode()
                            .Content.ReadFromJsonAsync<T>(Json, Cancellation);
                if (current is not null && condition(current))
                {
                    return current;
                }

                if (TimeProvider.System.GetElapsedTime(started) > Timeout)
                {
                    throw new TimeoutException(
                        $"GET {path} did not satisfy {expectation} within {Timeout.TotalSeconds} s: it was {JsonSerializer.Serialize(current, Json)}."
                    );
                }

                await Task.Delay(Interval, Cancellation);
            }
        }
    }
}
