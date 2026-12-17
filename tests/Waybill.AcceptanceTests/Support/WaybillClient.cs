using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Waybill.AcceptanceTests.Support;

/// <summary>
/// Calls the public API as any client does, with its JSON conventions, and cancels with the test.
/// </summary>
public sealed class WaybillClient(HttpClient http)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public Task<HttpResponseMessage> PostAsync<T>(string path, T body) =>
        http.PostAsJsonAsync(path, body, Json, Cancellation);

    public Task<HttpResponseMessage> PostAsync(string path) =>
        http.PostAsync(path, content: null, Cancellation);

    public Task<HttpResponseMessage> GetAsync(string path) => http.GetAsync(path, Cancellation);

    public async Task<T> GetAsync<T>(string path)
    {
        using var response = await GetAsync(path);
        response.StatusCode.Should().Be(HttpStatusCode.OK, "GET {0} should succeed", path);
        return await ReadAsync<T>(response);
    }

    /// <summary>The resource, or <see langword="null"/> while it does not exist yet.</summary>
    public async Task<T?> FindAsync<T>(string path)
        where T : class
    {
        using var response = await GetAsync(path);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.StatusCode.Should().Be(HttpStatusCode.OK, "GET {0} should succeed", path);
        return await ReadAsync<T>(response);
    }

    public static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<T>(Json, Cancellation)
        ?? throw new InvalidOperationException("The response has no body.");
}
