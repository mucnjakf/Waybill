using Waybill.Domain.Common;
using Xunit.Sdk;

namespace Waybill.Domain.Tests.Support;

/// <summary>Unwraps a <see cref="Result{T}"/> in a test and fails with a clear message on the wrong case.</summary>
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
}
