using Waybill.Domain.Common;

namespace Waybill.Application.Common;

public static class ResultExtensions
{
    extension<T>(Result<T> result)
        where T : notnull
    {
        /// <summary>
        /// The value of a result whose refusal the caller has already ruled out; a refusal here is a
        /// programming error and throws.
        /// </summary>
        public T OrThrow() =>
            result switch
            {
                T value => value,
                RuleViolation violation => throw new InvalidOperationException(violation.Reason),
            };
    }
}
