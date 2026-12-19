using Waybill.Application.Common.Providers;

namespace Waybill.Application.Notifications;

/// <summary>The outcome of handing a message to the notification provider.</summary>
public union NotificationDelivery(MessageAccepted, ProviderFailure);
