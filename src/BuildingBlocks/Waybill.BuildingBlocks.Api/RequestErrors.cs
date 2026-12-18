using Waybill.SharedKernel;

namespace Waybill.BuildingBlocks.Api;

/// <summary>
/// Collects what is wrong with a request, field by field, so that a client learns about every
/// problem at once. Each check returns the valid value, or <see langword="null"/> after recording why.
/// </summary>
public sealed class RequestErrors
{
    private readonly Dictionary<string, List<string>> _errors = [];

    public bool IsEmpty => _errors.Count == 0;

    public void Add(string field, string error)
    {
        if (!_errors.TryGetValue(field, out var errors))
        {
            errors = [];
            _errors.Add(field, errors);
        }

        errors.Add(error);
    }

    public T? Valid<T>(string field, Result<T> result)
        where T : class =>
        result switch
        {
            T value => value,
            RuleViolation violation => Invalid<T>(field, violation.Reason),
        };

    public string? Text(string field, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            Add(field, "A value is required.");
            return null;
        }

        return value.Trim();
    }

    public IReadOnlyDictionary<string, string[]> ToDictionary() =>
        _errors.ToDictionary(entry => entry.Key, entry => entry.Value.ToArray());

    private T? Invalid<T>(string field, string error)
        where T : class
    {
        Add(field, error);
        return null;
    }
}
