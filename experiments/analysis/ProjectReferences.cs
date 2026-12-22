using System.Xml.Linq;

namespace Waybill.Analysis;

/// <summary>Which projects a project can use: those it references, directly or through other projects.</summary>
public sealed class ProjectReferences(IReadOnlyDictionary<string, IReadOnlyList<string>> direct)
{
    /// <summary>Reads the project files, each given by its path.</summary>
    public static ProjectReferences Of(IEnumerable<string> projectFiles) =>
        new(
            projectFiles.ToDictionary(NameOf, IReadOnlyList<string> (file) =>
                [
                    .. XDocument
                        .Load(file)
                        .Descendants("ProjectReference")
                        .Select(reference => NameOf(reference.Attribute("Include")!.Value)),
                ]
            )
        );

    public bool CanUse(string project, string other)
    {
        HashSet<string> seen = [];
        Queue<string> next = new([project]);
        while (next.TryDequeue(out var current))
        {
            foreach (var reference in direct.GetValueOrDefault(current, []).Where(seen.Add))
            {
                next.Enqueue(reference);
            }
        }

        return seen.Contains(other);
    }

    private static string NameOf(string path) =>
        Path.GetFileNameWithoutExtension(path.Replace('\\', '/'));
}
