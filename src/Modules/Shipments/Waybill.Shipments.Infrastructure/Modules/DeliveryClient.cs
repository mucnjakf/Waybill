using System.Net;
using Microsoft.AspNetCore.Mvc;
using Waybill.BuildingBlocks.Application;
using Waybill.BuildingBlocks.Infrastructure.Messaging;
using Waybill.BuildingBlocks.Infrastructure.Providers;
using Waybill.Delivery.Contracts;
using Waybill.SharedKernel;
using Waybill.Shipments.Application;
using Wolverine;

namespace Waybill.Shipments.Infrastructure.Modules;

/// <summary>
/// The Delivery service: a query goes over HTTP, a command over the broker. Either way, a transport
/// error or a time-out is a <see cref="ServiceUnavailableException"/>.
/// </summary>
internal sealed class DeliveryClient(
    HttpClient httpClient,
    IMessageBus bus,
    TimeProvider timeProvider
) : IDelivery
{
    public const string Section = "Waybill:Delivery";

    /// <summary>
    /// <c>GET internal/pickup-slots/{id}</c> answers 204 if the slot can be booked, or 422 with the
    /// reason.
    /// </summary>
    public async Task<Result<PickupSlotId>> FindSlotAsync(
        PickupSlotId id,
        PostalCode pickupPostalCode,
        CancellationToken cancellationToken
    )
    {
        try
        {
            using var response = await httpClient.GetAsync(
                $"internal/pickup-slots/{id}?postalCode={pickupPostalCode}",
                cancellationToken
            );
            if (response.StatusCode == HttpStatusCode.UnprocessableEntity)
            {
                var problem = await ProviderFailures.ReadAsync<ProblemDetails>(
                    response,
                    cancellationToken
                );
                return new RuleViolation(problem.Detail ?? "Delivery refused the pickup slot.");
            }

            response.EnsureSuccessStatusCode();
            return id;
        }
        catch (Exception exception)
            when (ProviderFailures.IsProviderFailure(exception, cancellationToken))
        {
            throw new ServiceUnavailableException("Delivery", exception);
        }
    }

    public async Task<Result<ShipmentId>> RedirectAsync(
        ShipmentId shipmentId,
        PostalCode deliveryPostalCode,
        CancellationToken cancellationToken
    )
    {
        var answer = await AskAsync<RedirectDelivery, DeliveryRedirection>(
            validUntil => new RedirectDelivery(shipmentId, deliveryPostalCode, validUntil),
            cancellationToken
        );
        return answer.RefusalReason is { } reason ? new RuleViolation(reason) : shipmentId;
    }

    public async Task<Result<ShipmentId>> CancelPickupAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    )
    {
        var answer = await AskAsync<CancelPickup, PickupCancellation>(
            validUntil => new CancelPickup(shipmentId, validUntil),
            cancellationToken
        );
        return answer.RefusalReason is { } reason ? new RuleViolation(reason) : shipmentId;
    }

    /// <summary>Asks over the broker; the request says until when the answer is waited for.</summary>
    private async Task<TAnswer> AskAsync<TRequest, TAnswer>(
        Func<DateTimeOffset, TRequest> requestValidUntil,
        CancellationToken cancellationToken
    )
        where TRequest : class
        where TAnswer : class
    {
        try
        {
            return await bus.AskServiceAsync<TRequest, TAnswer>(
                requestValidUntil(timeProvider.GetUtcNow() + ProviderResilience.TotalTimeout),
                ProviderResilience.TotalTimeout,
                cancellationToken
            );
        }
        catch (TimeoutException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ServiceUnavailableException("Delivery", exception);
        }
    }
}
