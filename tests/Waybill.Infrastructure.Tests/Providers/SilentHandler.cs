using System.Diagnostics;

namespace Waybill.Infrastructure.Tests.Providers;

/// <summary>Accepts every request and never answers it, until the caller gives up.</summary>
internal sealed class SilentHandler : HttpMessageHandler
{
    private readonly Stopwatch _sinceStart = Stopwatch.StartNew();

    public int Requests { get; private set; }

    /// <summary>The time until the caller last gave up on a request.</summary>
    public TimeSpan Elapsed { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        Requests++;
        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            throw new UnreachableException();
        }
        finally
        {
            Elapsed = _sinceStart.Elapsed;
        }
    }
}
