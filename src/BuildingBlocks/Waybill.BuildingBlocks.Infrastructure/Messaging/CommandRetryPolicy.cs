using JasperFx;
using JasperFx.CodeGeneration;
using Wolverine.Configuration;
using Wolverine.ErrorHandling;
using Wolverine.Runtime.Handlers;

namespace Waybill.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// Retries the messages of one command handler after any failure: at first at once, for a lost race
/// or a dropped connection, then with longer waits, for a database that restarts. A message that still
/// fails is moved to the error queue, from where it can be replayed.
/// </summary>
internal sealed class CommandRetryPolicy(Type handler) : IHandlerPolicy
{
    /// <summary>The message keeps its place while it waits.</summary>
    private static readonly TimeSpan[] Cooldowns =
    [
        TimeSpan.FromMilliseconds(50),
        TimeSpan.FromMilliseconds(250),
        TimeSpan.FromSeconds(1),
    ];

    /// <summary>The message is put back in the database until it is due, so others go ahead.</summary>
    internal static readonly TimeSpan[] Delays =
    [
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(30),
        TimeSpan.FromMinutes(2),
    ];

    public void Apply(
        IReadOnlyList<HandlerChain> chains,
        GenerationRules rules,
        IServiceContainer container
    )
    {
        foreach (var chain in chains.Where(IsHandled))
        {
            chain
                .OnAnyException()
                .RetryWithCooldown(Cooldowns)
                .Then.ScheduleRetry(Delays)
                .Then.MoveToErrorQueue();
        }
    }

    private bool IsHandled(HandlerChain chain) =>
        chain.HandlerCalls().Any(call => call.HandlerType == handler);
}
