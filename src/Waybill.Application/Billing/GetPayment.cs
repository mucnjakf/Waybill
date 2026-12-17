using Waybill.Domain.Billing;
using Waybill.Domain.Common;

namespace Waybill.Application.Billing;

/// <summary>O7: the payment of a shipment, if one was recorded.</summary>
public sealed class GetPayment(IPaymentRepository payments)
{
    public Task<Payment?> ExecuteAsync(
        ShipmentId shipmentId,
        CancellationToken cancellationToken
    ) => payments.FindByShipmentAsync(shipmentId, cancellationToken);
}
