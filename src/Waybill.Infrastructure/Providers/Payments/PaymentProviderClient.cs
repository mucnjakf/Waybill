using System.Net;
using Waybill.Application.Billing;
using Waybill.BuildingBlocks.Application.Providers;
using Waybill.BuildingBlocks.Infrastructure.Providers;
using Waybill.SharedKernel;

namespace Waybill.Infrastructure.Providers.Payments;

/// <summary>
/// The payment provider's HTTP API:
/// <list type="bullet">
/// <item><c>POST payments/authorizations</c>: 200 with the reference, or 422 with the decline reason;</item>
/// <item><c>POST payments/authorizations/{reference}/capture</c>: 204;</item>
/// <item><c>POST payments/authorizations/{reference}/void</c>: 204.</item>
/// </list>
/// Any other answer, and any transport error or time-out, is a <see cref="ProviderFailure"/>.
/// </summary>
internal sealed class PaymentProviderClient(HttpClient httpClient) : IPaymentProvider
{
    public const string Section = "Waybill:PaymentProvider";

    public async Task<PaymentAuthorization> AuthorizeAsync(
        ShipmentId shipmentId,
        Money amount,
        CancellationToken cancellationToken
    )
    {
        try
        {
            using var response = await httpClient.PostAsJsonAsync(
                "payments/authorizations",
                new AuthorizationRequest(shipmentId.Value, amount.Amount, amount.Currency.IsoCode),
                cancellationToken
            );
            return response.StatusCode switch
            {
                HttpStatusCode.OK => new AuthorizationApproved(
                    (
                        await ProviderFailures.ReadAsync<AuthorizationApprovedResponse>(
                            response,
                            cancellationToken
                        )
                    ).Reference
                ),
                HttpStatusCode.UnprocessableEntity => new AuthorizationDeclined(
                    (
                        await ProviderFailures.ReadAsync<AuthorizationDeclinedResponse>(
                            response,
                            cancellationToken
                        )
                    ).Reason
                ),
                // Status codes are an open set; everything outside the contract is a failure.
                _ => ProviderFailures.UnexpectedStatus(response),
            };
        }
        catch (Exception exception)
            when (ProviderFailures.IsProviderFailure(exception, cancellationToken))
        {
            return ProviderFailures.From(exception);
        }
    }

    public Task<ProviderCallResult> CaptureAsync(
        string providerReference,
        Money amount,
        CancellationToken cancellationToken
    ) =>
        PostAsync(
            $"payments/authorizations/{Uri.EscapeDataString(providerReference)}/capture",
            JsonContent.Create(new CaptureRequest(amount.Amount, amount.Currency.IsoCode)),
            cancellationToken
        );

    public Task<ProviderCallResult> VoidAsync(
        string providerReference,
        CancellationToken cancellationToken
    ) =>
        PostAsync(
            $"payments/authorizations/{Uri.EscapeDataString(providerReference)}/void",
            content: null,
            cancellationToken
        );

    private async Task<ProviderCallResult> PostAsync(
        string path,
        HttpContent? content,
        CancellationToken cancellationToken
    )
    {
        try
        {
            using var response = await httpClient.PostAsync(path, content, cancellationToken);
            return response.StatusCode == HttpStatusCode.NoContent
                ? new ProviderAccepted()
                : ProviderFailures.UnexpectedStatus(response);
        }
        catch (Exception exception)
            when (ProviderFailures.IsProviderFailure(exception, cancellationToken))
        {
            return ProviderFailures.From(exception);
        }
        finally
        {
            content?.Dispose();
        }
    }
}
