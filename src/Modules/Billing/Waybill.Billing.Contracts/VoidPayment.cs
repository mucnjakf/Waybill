using Waybill.SharedKernel;

namespace Waybill.Billing.Contracts;

/// <summary>
/// Asks Billing to release the authorised payment of a shipment that will not be booked. A shipment
/// without an authorised payment is left as it is.
/// </summary>
public sealed record VoidPayment(ShipmentId ShipmentId);
