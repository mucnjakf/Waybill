namespace Waybill.SharedKernel;

public static class ResultSequences
{
    extension<T>(IEnumerable<Result<T>> results)
        where T : notnull
    {
        /// <summary>Every value, in order, or the first refusal.</summary>
        public Result<IReadOnlyList<T>> AllOrFirstRefusal()
        {
            List<T> values = [];
            foreach (var result in results)
            {
                var refusal = result switch
                {
                    T value => Collect(values, value),
                    RuleViolation violation => violation,
                };
                if (refusal is not null)
                {
                    return refusal;
                }
            }

            return values;
        }
    }

    private static RuleViolation? Collect<T>(List<T> values, T value)
    {
        values.Add(value);
        return null;
    }
}
