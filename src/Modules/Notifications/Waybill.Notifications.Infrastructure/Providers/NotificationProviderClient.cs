using System.Net;
using Waybill.BuildingBlocks.Application.Providers;
using Waybill.BuildingBlocks.Infrastructure.Providers;
using Waybill.Notifications.Application;

namespace Waybill.Notifications.Infrastructure.Providers;

/// <summary>
/// The notification provider's HTTP API: <c>POST messages</c> answers 202 with the message
/// identifier. Any other answer, and any transport error or time-out, is a <see cref="ProviderFailure"/>.
/// </summary>
internal sealed class NotificationProviderClient(HttpClient httpClient) : INotificationProvider
{
    public const string Section = "Waybill:NotificationProvider";

    public async Task<NotificationDelivery> SendAsync(
        NotificationMessage message,
        CancellationToken cancellationToken
    )
    {
        try
        {
            using var response = await httpClient.PostAsJsonAsync(
                "messages",
                new MessageRequest(
                    message.Channel.ToString(),
                    message.Recipient,
                    message.Template.ToString(),
                    message.TrackingNumber.Value,
                    message.PickupCode
                ),
                cancellationToken
            );
            return response.StatusCode == HttpStatusCode.Accepted
                ? new MessageAccepted(
                    (
                        await ProviderFailures.ReadAsync<MessageAcceptedResponse>(
                            response,
                            cancellationToken
                        )
                    ).MessageId
                )
                : ProviderFailures.UnexpectedStatus(response);
        }
        catch (Exception exception)
            when (ProviderFailures.IsProviderFailure(exception, cancellationToken))
        {
            return ProviderFailures.From(exception);
        }
    }
}
