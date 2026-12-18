namespace Waybill.BuildingBlocks.Application.Providers;

/// <summary>
/// An external provider could not be reached or did not answer in time, after the configured retries.
/// </summary>
public sealed record ProviderFailure(string Error);
