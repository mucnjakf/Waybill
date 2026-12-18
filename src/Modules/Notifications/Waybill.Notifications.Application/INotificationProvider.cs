using Waybill.BuildingBlocks.Application.Providers;

namespace Waybill.Notifications.Application;

/// <summary>
/// The external e-mail and SMS provider. Implementations translate transport errors and time-outs
/// into <see cref="ProviderFailure"/> instead of throwing.
/// </summary>
public interface INotificationProvider
{
    Task<NotificationDelivery> SendAsync(
        NotificationMessage message,
        CancellationToken cancellationToken
    );
}
