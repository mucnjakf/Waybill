namespace Waybill.Analysis.Tests;

public sealed class CognitiveComplexityTests
{
    [Fact]
    public void From_RepeatedWarnings_CountsEachMethodOnce()
    {
        const string Output = """
            C:\w\src\A.cs(10,5): warning S3776: Refactor this method to reduce its Cognitive Complexity from 3 to the 0 allowed. [C:\w\a.csproj]
            C:\w\src\A.cs(30,5): warning S3776: Refactor this method to reduce its Cognitive Complexity from 12 to the 0 allowed. [C:\w\a.csproj]
            C:\w\src\A.cs(40,5): warning S101: Rename class. [C:\w\a.csproj]
              C:\w\src\A.cs(10,5): warning S3776: Refactor this method to reduce its Cognitive Complexity from 3 to the 0 allowed. [C:\w\a.csproj]
            """;

        CognitiveComplexity.From(Output).ByMethod.Values.Should().BeEquivalentTo([3, 12]);
    }
}
