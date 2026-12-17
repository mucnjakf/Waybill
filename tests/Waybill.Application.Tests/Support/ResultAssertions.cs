using Waybill.Application.Common;
using Waybill.Domain.Common;
using Xunit.Sdk;

namespace Waybill.Application.Tests.Support;

/// <summary>Unwraps a result union in a test and fails with a clear message on the wrong case.</summary>
internal static class ResultAssertions
{
    extension<T>(Result<T> result)
        where T : notnull
    {
        public T ShouldSucceed() =>
            result switch
            {
                T value => value,
                RuleViolation violation => throw new XunitException(
                    $"Expected success, but a business rule refused: {violation.Reason}"
                ),
            };

        public RuleViolation ShouldBeRefused() =>
            result switch
            {
                T value => throw new XunitException($"Expected a rule violation, but got {value}."),
                RuleViolation violation => violation,
            };
    }

    extension<T>(CommandResult<T> result)
        where T : notnull
    {
        public T ShouldSucceed() =>
            result switch
            {
                T value => value,
                NotFound notFound => throw new XunitException(
                    $"Expected success, but {notFound.Resource} {notFound.Key} was not found."
                ),
                RuleViolation violation => throw new XunitException(
                    $"Expected success, but a business rule refused: {violation.Reason}"
                ),
            };

        public RuleViolation ShouldBeRefused() =>
            result switch
            {
                T value => throw new XunitException($"Expected a rule violation, but got {value}."),
                NotFound notFound => throw new XunitException(
                    $"Expected a rule violation, but {notFound.Resource} {notFound.Key} was not found."
                ),
                RuleViolation violation => violation,
            };

        public NotFound ShouldBeNotFound() =>
            result switch
            {
                T value => throw new XunitException($"Expected not found, but got {value}."),
                NotFound notFound => notFound,
                RuleViolation violation => throw new XunitException(
                    $"Expected not found, but a business rule refused: {violation.Reason}"
                ),
            };
    }
}
