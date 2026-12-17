namespace Waybill.Application.Billing;

/// <summary>The payment provider refused to reserve the amount.</summary>
public sealed record AuthorizationDeclined(string Reason);
