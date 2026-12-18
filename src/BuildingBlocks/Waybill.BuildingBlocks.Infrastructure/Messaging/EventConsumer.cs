namespace Waybill.BuildingBlocks.Infrastructure.Messaging;

/// <summary>
/// A context that reacts to integration events: its handler and the durable local queue the handler
/// listens on. Each consumer receives its own copy of every event it handles, so a failing consumer
/// does not hold up the others.
/// </summary>
public sealed record EventConsumer(string Queue, Type Handler);
