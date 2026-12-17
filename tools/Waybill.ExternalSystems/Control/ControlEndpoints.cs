using Microsoft.AspNetCore.Http.HttpResults;
using Waybill.ExternalSystems.Simulation;

namespace Waybill.ExternalSystems.Control;

/// <summary>
/// Changes a provider's behaviour while the system runs, so that the experiment harness can inject
/// an outage or a degradation and remove it again without restarting anything.
/// </summary>
internal static class ControlEndpoints
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapControlEndpoints()
        {
            var control = app.MapGroup("/control/{provider}").WithTags("Fault injection");
            control.MapGet("/", Get);
            control.MapPut("/", Change);
            control.MapDelete("/", Reset);
        }
    }

    private static Results<Ok<ProviderBehaviour>, NotFound> Get(
        string provider,
        IServiceProvider services
    ) =>
        Find(provider, services) is { } simulator
            ? TypedResults.Ok(simulator.Current)
            : TypedResults.NotFound();

    private static Results<Ok<ProviderBehaviour>, ValidationProblem, NotFound> Change(
        string provider,
        ProviderBehaviour behaviour,
        IServiceProvider services
    )
    {
        if (Find(provider, services) is not { } simulator)
        {
            return TypedResults.NotFound();
        }

        if (behaviour.Problems() is { Count: > 0 } problems)
        {
            return TypedResults.ValidationProblem(
                new Dictionary<string, string[]> { ["behaviour"] = [.. problems] }
            );
        }

        simulator.Change(behaviour);
        return TypedResults.Ok(simulator.Current);
    }

    private static Results<Ok<ProviderBehaviour>, NotFound> Reset(
        string provider,
        IServiceProvider services
    )
    {
        if (Find(provider, services) is not { } simulator)
        {
            return TypedResults.NotFound();
        }

        simulator.Reset();
        return TypedResults.Ok(simulator.Current);
    }

    private static ProviderSimulator? Find(string provider, IServiceProvider services) =>
        SimulatedProviders.All.Contains(provider)
            ? services.GetRequiredKeyedService<ProviderSimulator>(provider)
            : null;
}
