namespace Waybill.Application.Notifications;

/// <summary>The notification provider accepted the message for delivery.</summary>
public sealed record MessageAccepted(string ProviderMessageId);
