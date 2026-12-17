namespace Waybill.Infrastructure.Messaging;

/// <summary>
/// A context that reacts to domain events: its handler and the durable local queue the handler
/// listens on. Each consumer receives its own copy of every event it handles, so a failing consumer
/// does not hold up the others.
/// </summary>
internal sealed record EventConsumer(string Queue, Type Handler);
