namespace Waybill.Harness;

/// <summary>A Compose env file: comments and order are kept, values can be replaced.</summary>
public sealed class EnvFile
{
    private readonly List<string> lines;

    private EnvFile(List<string> lines) => this.lines = lines;

    public static EnvFile Read(string file) => new([.. File.ReadAllLines(file)]);

    /// <summary>Every variable with its value.</summary>
    public IReadOnlyDictionary<string, string> Values =>
        lines
            .Where(IsSetting)
            .Select(line => line.Split('=', 2))
            .ToDictionary(pair => pair[0].Trim(), pair => pair[1].Trim());

    public string this[string name] =>
        Values.TryGetValue(name, out var value)
            ? value
            : throw new InvalidDataException($"The env file sets no {name}.");

    public void Set(string name, string value)
    {
        var index = lines.FindIndex(line =>
            IsSetting(line) && line.Split('=', 2)[0].Trim() == name
        );
        if (index < 0)
        {
            throw new InvalidDataException($"The env file sets no {name}.");
        }

        lines[index] = $"{name}={value}";
    }

    public void Write(string file) => File.WriteAllLines(file, lines);

    private static bool IsSetting(string line) =>
        line.Contains('=', StringComparison.Ordinal) && !line.TrimStart().StartsWith('#');
}
