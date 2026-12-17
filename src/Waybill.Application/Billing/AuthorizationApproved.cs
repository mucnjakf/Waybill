namespace Waybill.Application.Billing;

/// <summary>The payment provider reserved the amount; the reference identifies the authorisation.</summary>
public sealed record AuthorizationApproved(string ProviderReference);
