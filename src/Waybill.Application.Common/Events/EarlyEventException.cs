namespace Waybill.Application.Common.Events;

/// <summary>
/// Thrown by an event handler when the event builds on an earlier one that has not arrived yet. The
/// messaging infrastructure delivers the event again later, a few times.
/// </summary>
public sealed class EarlyEventException : Exception
{
    public EarlyEventException() { }

    public EarlyEventException(string message)
        : base(message) { }

    public EarlyEventException(string message, Exception innerException)
        : base(message, innerException) { }
}
