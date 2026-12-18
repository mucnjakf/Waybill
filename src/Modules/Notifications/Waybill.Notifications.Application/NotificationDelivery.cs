using Waybill.BuildingBlocks.Application.Providers;

namespace Waybill.Notifications.Application;

/// <summary>The outcome of handing a message to the notification provider.</summary>
public union NotificationDelivery(MessageAccepted, ProviderFailure);
