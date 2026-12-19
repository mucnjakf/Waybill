namespace Waybill.Application.Shipments;

/// <summary>
/// The Pricing service could not be reached or did not answer in time, after the configured retries.
/// Like a database that is down, this is not a booking outcome: the request fails and can be repeated.
/// </summary>
public sealed class PricingUnavailableException(Exception innerException)
    : Exception("The Pricing service is unavailable.", innerException);
