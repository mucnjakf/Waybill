using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Waybill.BuildingBlocks.Application;
using Waybill.BuildingBlocks.Infrastructure.Providers;
using Waybill.Delivery.Contracts;
using Waybill.Infrastructure.Tests.Support;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;
using Waybill.Shipments.Infrastructure.Modules;

namespace Waybill.Infrastructure.Tests.Providers;

/// <summary>
/// How Shipments asks the Delivery service about a pickup slot, with the network replaced by a stub.
/// The resilience settings are those of the Pricing client, whose tests cover them.
/// </summary>
public sealed class DeliveryClientTests(PostgresFixture postgres)
{
    private static readonly PickupSlotId Slot = PickupSlotId.New(TestData.Now);

    [Fact]
    public async Task A_slot_that_can_be_booked_is_returned()
    {
        var stub = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.NoContent));

        (await FindSlotAsync(stub)).Should().Be(new Result<PickupSlotId>(Slot));

        stub.Requests.Should()
            .Equal((HttpMethod.Get, $"/internal/pickup-slots/{Slot}?postalCode=10000", null));
    }

    [Fact]
    public async Task A_refusal_returns_the_reason()
    {
        var stub = new StubHandler(_ =>
            StubHandler.Json(HttpStatusCode.UnprocessableEntity, """{"detail":"Other area"}""")
        );

        (await FindSlotAsync(stub))
            .Should()
            .Be(new Result<PickupSlotId>(new RuleViolation("Other area")));

        stub.Requests.Should().ContainSingle("a refusal is an answer");
    }

    [Fact]
    public async Task A_service_that_refuses_connections_is_unavailable_after_two_retries()
    {
        var stub = new StubHandler(_ => throw new HttpRequestException("Connection refused"));

        var act = () => FindSlotAsync(stub);

        await act.Should().ThrowAsync<ServiceUnavailableException>();
        stub.Requests.Should().HaveCount(1 + ProviderResilience.MaxRetryAttempts);
    }

    private async Task<Result<PickupSlotId>> FindSlotAsync(HttpMessageHandler network)
    {
        await using var system = await TestSystem.StartAsync(postgres, services =>
            services
                .AddHttpClient(DeliveryClient.Section)
                .ConfigurePrimaryHttpMessageHandler(() => network)
        );
        await using var scope = system.Services.CreateAsyncScope();
        return await scope
            .ServiceProvider.GetRequiredService<IDelivery>()
            .FindSlotAsync(Slot, TestData.Sender.Address.PostalCode, CancellationToken.None);
    }
}
