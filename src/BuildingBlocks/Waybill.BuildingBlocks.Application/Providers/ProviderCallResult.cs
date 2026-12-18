namespace Waybill.BuildingBlocks.Application.Providers;

/// <summary>The outcome of a provider request that either succeeds or fails, with nothing to return.</summary>
public union ProviderCallResult(ProviderAccepted, ProviderFailure);
