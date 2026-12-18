using System.Globalization;
using System.Text.Json;
using Polly;
using Waybill.BuildingBlocks.Application.Providers;

namespace Waybill.BuildingBlocks.Infrastructure.Providers;

/// <summary>Translates what can go wrong when calling a provider into a <see cref="ProviderFailure"/>.</summary>
public static class ProviderFailures
{
    /// <summary>
    /// Transport errors, time-outs, an open circuit and malformed answers are provider failures. A
    /// cancellation requested by the caller is not: it propagates.
    /// </summary>
    public static bool IsProviderFailure(
        Exception exception,
        CancellationToken cancellationToken
    ) =>
        exception
            is HttpRequestException
                or ExecutionRejectedException
                or JsonException
                or InvalidDataException
        || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested);

    public static ProviderFailure From(Exception exception) =>
        new($"{exception.GetType().Name}: {exception.Message}");

    public static ProviderFailure UnexpectedStatus(HttpResponseMessage response) =>
        new(
            string.Create(
                CultureInfo.InvariantCulture,
                $"The provider answered with status {(int)response.StatusCode}."
            )
        );

    /// <summary>Reads a JSON body that the contract requires; an empty body is a malformed answer.</summary>
    public static async Task<T> ReadAsync<T>(
        HttpResponseMessage response,
        CancellationToken cancellationToken
    )
        where T : class =>
        await response.Content.ReadFromJsonAsync<T>(cancellationToken)
        ?? throw new InvalidDataException($"The provider sent no {typeof(T).Name}.");
}
