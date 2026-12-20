using System.Net;
using System.Text.Json;
using Waybill.Api.Tests.Support;

namespace Waybill.Api.Tests;

public sealed class OpenApiTests(ApiFactory factory)
{
    private readonly ApiClient _client = new(factory.CreateClient());

    [Fact]
    public async Task The_document_describes_the_twelve_public_operations()
    {
        using var response = await _client.GetAsync("/openapi/v1.json");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)
        );
        var operations = document
            .RootElement.GetProperty("paths")
            .EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject())
            .Select(operation => operation.Value.GetProperty("operationId").GetString());

        operations
            .Should()
            .BeEquivalentTo(
                "GetTrackingTimeline",
                "GetShipment",
                "BookShipment",
                "RedirectShipment",
                "CancelShipment",
                "GetQuote",
                "ListTariffs",
                "GetPayment",
                "ListPickupSlots",
                "ConfirmPickup",
                "RecordDeliveryAttempt",
                "ListNotifications"
            );
    }
}
