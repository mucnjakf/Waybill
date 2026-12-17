using System.Net;
using Waybill.ExternalSystems.Simulation;
using Waybill.ExternalSystems.Tests.Support;

namespace Waybill.ExternalSystems.Tests;

public sealed class ControlTests : IAsyncDisposable
{
    private readonly MockFactory _mock = new();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_fault_can_be_injected_and_removed_at_run_time()
    {
        var http = _mock.CreateClient();
        var authorize = () =>
            http.PostAsJsonAsync(
                "/payments/authorizations",
                new
                {
                    shipmentId = Guid.NewGuid(),
                    amount = 10m,
                    currency = "EUR",
                },
                Cancellation
            );

        using var injected = await http.PutAsJsonAsync(
            "/control/payments",
            new ProviderBehaviour(0, 1m),
            Cancellation
        );
        using var failing = await authorize();
        using var reset = await http.DeleteAsync("/control/payments", Cancellation);
        using var healthy = await authorize();

        injected.StatusCode.Should().Be(HttpStatusCode.OK);
        failing.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await reset.Content.ReadFromJsonAsync<ProviderBehaviour>(Cancellation))
            .Should()
            .Be(new ProviderBehaviour(0, 0m));
        healthy.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Added_latency_slows_every_request_down()
    {
        var http = _mock.CreateClient();
        (
            await http.PutAsJsonAsync(
                "/control/notifications",
                new ProviderBehaviour(300, 0m),
                Cancellation
            )
        ).EnsureSuccessStatusCode();

        var started = TimeProvider.System.GetTimestamp();
        using var response = await http.PostAsJsonAsync(
            "/messages",
            new
            {
                channel = "Email",
                recipient = "a@example.com",
                template = "BookingConfirmed",
                trackingNumber = "WB000000000001",
            },
            Cancellation
        );

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        TimeProvider
            .System.GetElapsedTime(started)
            .Should()
            .BeGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(300));
    }

    [Fact]
    public async Task An_invalid_behaviour_is_400_and_an_unknown_provider_404()
    {
        var http = _mock.CreateClient();

        using var invalid = await http.PutAsJsonAsync(
            "/control/payments",
            new ProviderBehaviour(-1, 2m),
            Cancellation
        );
        using var unknown = await http.GetAsync("/control/couriers", Cancellation);

        invalid.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        unknown.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    public ValueTask DisposeAsync() => _mock.DisposeAsync();
}
