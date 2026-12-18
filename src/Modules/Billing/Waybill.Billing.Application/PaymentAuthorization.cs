using Waybill.BuildingBlocks.Application.Providers;

namespace Waybill.Billing.Application;

/// <summary>The outcome of asking the payment provider to authorise a payment.</summary>
public union PaymentAuthorization(AuthorizationApproved, AuthorizationDeclined, ProviderFailure);
