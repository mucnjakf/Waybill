namespace Waybill.ExternalSystems.Simulation;

internal static class SimulatedFailure
{
    /// <summary>A transient failure, which a resilient client may retry.</summary>
    public static IResult Response(ProviderSimulator simulator) =>
        TypedResults.Problem(
            statusCode: StatusCodes.Status503ServiceUnavailable,
            title: $"The simulated {simulator.Name} provider failed this request."
        );
}
