namespace Waybill.Billing.Domain;

public enum PaymentStatus
{
    Authorized,
    Declined,
    Captured,
    Voided,
}
