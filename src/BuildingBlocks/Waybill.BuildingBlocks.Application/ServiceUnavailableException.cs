namespace Waybill.BuildingBlocks.Application;

/// <summary>
/// Another service could not be reached or did not answer in time, after the configured retries. Like
/// a database that is down, this is not an outcome of the use case: the request fails with 503 and can
/// be repeated.
/// </summary>
public sealed class ServiceUnavailableException(string service, Exception innerException)
    : Exception($"The {service} service is unavailable.", innerException);
