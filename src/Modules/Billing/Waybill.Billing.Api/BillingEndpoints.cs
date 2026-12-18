using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Waybill.Billing.Application;
using Waybill.BuildingBlocks.Api;
using Waybill.SharedKernel;

namespace Waybill.Billing.Api;

public static class BillingEndpoints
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
