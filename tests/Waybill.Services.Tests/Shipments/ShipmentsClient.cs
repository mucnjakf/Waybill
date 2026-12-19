using System.Text;
using Waybill.Services.Tests.Support;
using Waybill.Shipments.Api;
using Waybill.Shipments.Domain;

namespace Waybill.Services.Tests.Shipments;

/// <summary>
/// Calls the service the way a client does, reads its JSON with the API's conventions, and cancels
/// with the test.
/// </summary>
internal sealed class ShipmentsClient(HttpClient http)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public Task<HttpResponseMessage> PostAsync<T>(string path, T body) =>
        http.PostAsJsonAsync(path, body, HttpPolling.Json, Cancellation);

    public Task<HttpResponseMessage> PostAsync(string path) =>
        http.PostAsync(path, content: null, Cancellation);

    public Task<HttpResponseMessage> PostJsonAsync(string path, string json) =>
        http.PostAsync(
            path,
            new StringContent(json, Encoding.UTF8, "application/json"),
            Cancellation
        );

    public Task<HttpResponseMessage> GetAsync(string path) => http.GetAsync(path, Cancellation);

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(HttpPolling.Json, Cancellation))!;

    public async Task<ShipmentResponse> ShipmentAsync(Guid id) =>
        (
            await http.GetFromJsonAsync<ShipmentResponse>(
                $"/api/shipments/{id}",
                HttpPolling.Json,
                Cancellation
            )
        )!;

    /// <summary>Waits until a message has moved the shipment to the given status.</summary>
    public Task<ShipmentResponse> ShipmentInAsync(ShipmentStatus status, Guid id) =>
        http.EventuallyAsync<ShipmentResponse>($"/api/shipments/{id}", s => s.Status == status);

    /// <summary>Books a shipment and waits until the booking is confirmed or rejected.</summary>
    public async Task<ShipmentResponse> BookAsync(BookShipmentRequest booking)
    {
        using var response = await PostAsync("/api/shipments", booking);
        response.EnsureSuccessStatusCode();
        return await http.EventuallyAsync<ShipmentResponse>(
            response.Headers.Location!.ToString(),
            shipment => shipment.Status is not ShipmentStatus.Pending
        );
    }
}
