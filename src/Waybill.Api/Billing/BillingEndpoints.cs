using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Waybill.Application.Billing;
using Waybill.BuildingBlocks.Api;
using Waybill.SharedKernel;

namespace Waybill.Api.Billing;

internal static class BillingEndpoints
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapBillingEndpoints()
        {
            var billing = app.MapGroup("/api/billing").WithTags("Billing");
            billing.MapGet("/payments/{shipmentId:guid}", GetPaymentAsync).WithName("GetPayment");
        }
    }

    /// <summary>O7.</summary>
    private static async Task<
        Results<Ok<PaymentResponse>, NotFound<ProblemDetails>>
    > GetPaymentAsync(
        Guid shipmentId,
        GetPayment getPayment,
        CancellationToken cancellationToken
    ) =>
        await getPayment.ExecuteAsync(ShipmentId.From(shipmentId), cancellationToken) is { } payment
            ? TypedResults.Ok(PaymentResponse.From(payment))
            : ApiResults.NotFound("Payment for shipment", shipmentId.ToString());
}
