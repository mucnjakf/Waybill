using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using Waybill.Delivery.Api;
using Waybill.SharedKernel;
using Waybill.Shipments.Api;
using Waybill.Shipments.Domain;

namespace Waybill.Api.Tests.Support;

/// <summary>
/// Calls the API the way a client does, reads its JSON with the API's conventions, and cancels with
/// the test.
/// </summary>
internal sealed class ApiClient(HttpClient http)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>
    /// How long state updated by a message may take to appear. Long enough for the connections to the
    /// broker to be opened again after an outage.
    /// </summary>
    private static readonly TimeSpan EventuallyTimeout = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(50);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public Task<HttpResponseMessage> PostAsync<T>(string path, T body) =>
        http.PostAsJsonAsync(path, body, Json, Cancellation);

    public Task<HttpResponseMessage> PostAsync(string path) =>
        http.PostAsync(path, content: null, Cancellation);

    public Task<HttpResponseMessage> PostJsonAsync(string path, string json) =>
        http.PostAsync(
            path,
            new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
            Cancellation
        );

    public Task<HttpResponseMessage> GetAsync(string path) => http.GetAsync(path, Cancellation);

    public async Task<T> GetAsync<T>(string path) =>
        (await http.GetFromJsonAsync<T>(path, Json, Cancellation))!;

    /// <summary>
    /// Reads a resource until it satisfies the condition, for state that an event consumer updates
    /// after the request that raised the event has returned.
    /// </summary>
    public async Task<T> EventuallyAsync<T>(
        string path,
        Func<T, bool> condition,
        [CallerArgumentExpression(nameof(condition))] string expectation = ""
    )
    {
        var started = TimeProvider.System.GetTimestamp();
        var last = await GetAsync<T>(path);
        while (!condition(last))
        {
            if (TimeProvider.System.GetElapsedTime(started) > EventuallyTimeout)
            {
                throw new TimeoutException(
                    $"GET {path} did not satisfy {expectation} within {EventuallyTimeout.TotalSeconds} s: it was {JsonSerializer.Serialize(last, Json)}."
                );
            }

            await Task.Delay(PollInterval, Cancellation);
            last = await GetAsync<T>(path);
        }

        return last;
    }

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json, Cancellation))!;

    public async Task<Guid> SenderSlotAsync() =>
        (
            await GetAsync<List<PickupSlotResponse>>(
                $"/api/delivery/pickup-slots?postalCode={TestData.SenderPostalCode}&date={TestData.FirstPickupDate:yyyy-MM-dd}"
            )
        )[0].Id;

    /// <summary>Books a shipment and waits until the booking is confirmed or rejected.</summary>
    public async Task<ShipmentResponse> BookAsync(
        decimal weightKg = 2m,
        ServiceLevel serviceLevel = ServiceLevel.Standard
    )
    {
        using var response = await PostAsync(
            "/api/shipments",
            TestData.Booking(await SenderSlotAsync(), weightKg, serviceLevel)
        );
        response.EnsureSuccessStatusCode();
        return await EventuallyAsync<ShipmentResponse>(
            response.Headers.Location!.ToString(),
            shipment => shipment.Status is not ShipmentStatus.Pending
        );
    }
}
