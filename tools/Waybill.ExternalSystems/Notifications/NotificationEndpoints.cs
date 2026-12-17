using System.Globalization;
using Waybill.ExternalSystems.Simulation;

namespace Waybill.ExternalSystems.Notifications;

/// <summary>The simulated e-mail and SMS provider: it accepts every well-formed message.</summary>
internal static class NotificationEndpoints
{
    private static readonly HashSet<string> Channels = ["Email", "Sms"];

    private static long _messages;

    extension(IEndpointRouteBuilder app)
    {
        public void MapNotificationEndpoints() =>
            app.MapPost("/messages", SendAsync).WithTags("Notification provider");
    }

    private static async Task<IResult> SendAsync(
        MessageRequest request,
        [FromKeyedServices(SimulatedProviders.Notifications)] ProviderSimulator simulator,
        CancellationToken cancellationToken
    )
    {
        if (await simulator.ShouldFailAsync(cancellationToken))
        {
            return SimulatedFailure.Response(simulator);
        }

        if (
            !Channels.Contains(request.Channel)
            || string.IsNullOrWhiteSpace(request.Recipient)
            || string.IsNullOrWhiteSpace(request.Template)
            || string.IsNullOrWhiteSpace(request.TrackingNumber)
        )
        {
            return TypedResults.BadRequest();
        }

        var messageId = string.Create(
            CultureInfo.InvariantCulture,
            $"MSG-{Interlocked.Increment(ref _messages):D12}"
        );
        return TypedResults.Accepted((string?)null, new MessageAccepted(messageId));
    }
}
