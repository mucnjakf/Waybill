using System.Globalization;
using System.Text.RegularExpressions;

namespace Waybill.Analysis;

/// <summary>The cognitive complexity of a stage's methods, as rule S3776 of SonarAnalyzer.CSharp counts it.</summary>
/// <param name="ByMethod">The complexity of every method above 0, by its place in the source.</param>
public sealed partial record CognitiveComplexity(IReadOnlyDictionary<string, int> ByMethod)
{
    /// <summary>The version the project file downloads.</summary>
    private const string AnalyzerVersion = "10.38.0.16364";

    /// <summary>The properties that make a build report the complexity; the settings are in the folder complexity.</summary>
    public static IReadOnlyList<string> BuildProperties(string analysisFolder) =>
        [
            $"-p:CustomAfterMicrosoftCommonTargets={Path.Combine(analysisFolder, "complexity", "complexity.targets")}",
            $"-p:ComplexityAnalyzer={Path.Combine(PackagesFolder, "sonaranalyzer.csharp", AnalyzerVersion, "analyzers", "SonarAnalyzer.CSharp.dll")}",
            "-p:TreatWarningsAsErrors=false",
        ];

    private static string PackagesFolder =>
        Environment.GetEnvironmentVariable("NUGET_PACKAGES")
        ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".nuget",
            "packages"
        );

    /// <summary>From a build's output, which repeats its warnings; each method counts once.</summary>
    public static CognitiveComplexity From(string buildOutput) =>
        new(
            Warning()
                .Matches(buildOutput)
                .Select(match =>
                    (
                        Place: match.Groups["place"].Value.Trim().Replace('\\', '/'),
                        Value: int.Parse(match.Groups["value"].Value, CultureInfo.InvariantCulture)
                    )
                )
                .Distinct()
                .ToDictionary(method => method.Place, method => method.Value)
        );

    [GeneratedRegex(
        @"^(?<place>.+?\(\d+,\d+\)): warning S3776: .*Cognitive Complexity from (?<value>\d+) to",
        RegexOptions.Multiline
    )]
    private static partial Regex Warning();
}
