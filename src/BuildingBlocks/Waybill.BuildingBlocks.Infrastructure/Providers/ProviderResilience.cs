using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace Waybill.BuildingBlocks.Infrastructure.Providers;

/// <summary>
/// The resilience settings of the provider clients, the same in every stage: short time-outs so that
/// a slow provider fails fast, two jittered retries, and a circuit breaker that stops calling a
/// provider that keeps failing. They replace the general defaults from the service defaults.
/// </summary>
public static class ProviderResilience
{
    public static readonly TimeSpan AttemptTimeout = TimeSpan.FromSeconds(1);

    public static readonly TimeSpan TotalTimeout = TimeSpan.FromSeconds(3);

    public const int MaxRetryAttempts = 2;

    extension(IHttpClientBuilder builder)
    {
        public IHttpClientBuilder AddProviderResilience()
        {
            // Experimental, but the documented way to replace the handler the service defaults add.
#pragma warning disable EXTEXP0001
            builder.RemoveAllResilienceHandlers();
#pragma warning restore EXTEXP0001
            builder.AddStandardResilienceHandler(Configure);
            return builder;
        }
    }

    private static void Configure(HttpStandardResilienceOptions options)
    {
        options.AttemptTimeout.Timeout = AttemptTimeout;
        options.TotalRequestTimeout.Timeout = TotalTimeout;

        options.Retry.MaxRetryAttempts = MaxRetryAttempts;
        options.Retry.BackoffType = DelayBackoffType.Exponential;
        options.Retry.Delay = TimeSpan.FromMilliseconds(100);
        options.Retry.UseJitter = true;

        options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(10);
        options.CircuitBreaker.FailureRatio = 0.5;
        options.CircuitBreaker.MinimumThroughput = 20;
        options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(5);
    }
}
