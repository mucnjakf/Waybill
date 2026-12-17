using System.Text.Json;
using System.Text.Json.Serialization;
using Waybill.Api.Delivery;
using Waybill.Api.Shipments;
using Waybill.Domain.Common;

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

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json, Cancellation))!;

    public async Task<Guid> SenderSlotAsync() =>
        (
            await GetAsync<List<PickupSlotResponse>>(
                $"/api/delivery/pickup-slots?postalCode={TestData.SenderPostalCode}&date={TestData.FirstPickupDate:yyyy-MM-dd}"
            )
        )[0].Id;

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
        return await ReadAsync<ShipmentResponse>(response);
    }
}
