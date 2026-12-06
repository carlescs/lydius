using Lydius.Api.Analyses;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;

namespace Lydius.Api.Tests;

public sealed class ComplexityUploadValidationTests
{
    [Fact]
    public void ComplexityJson_round_trips_and_handles_null()
    {
        var breakdown = new ComplexityBreakdown(4, 2, [new("if", 10, 5), new("&&", 10, 12), new("switch arm", 12, null)]);

        var json = ComplexityJson.Serialize(breakdown);
        var restored = ComplexityJson.Deserialize(json);

        Assert.NotNull(json);
        Assert.Equal(breakdown.Complexity, restored!.Complexity);
        Assert.Equal(breakdown.Maximum, restored.Maximum);
        Assert.Equal(breakdown.Points, restored.Points);
        Assert.Null(ComplexityJson.Serialize(null));
        Assert.Null(ComplexityJson.Deserialize(null));
    }

    [Fact]
    public void Accepts_a_valid_complexity_breakdown()
    {
        var finding = Finding(new ComplexityBreakdown(3, 15, [new("if", 5, 9), new("||", 5, 16)]));

        var errors = AnalysisUploadValidator.Validate(new AnalysisUploadRequest("main", "a1a1a1a", [finding], []));

        Assert.Empty(errors);
    }

    [Theory]
    [MemberData(nameof(AnalysisUploadTests.InvalidCode), MemberType = typeof(AnalysisUploadTests))]
    public void Rejects_invalid_complexity_and_snippet_payloads(string problem)
    {
        if (!problem.StartsWith("complexity-", StringComparison.Ordinal))
        {
            return;
        }

        var finding = Finding(problem switch
        {
            "complexity-low" => new ComplexityBreakdown(0, 15, []),
            "complexity-max" => new ComplexityBreakdown(2, -1, [new("if", 1)]),
            "complexity-kind" => new ComplexityBreakdown(2, 1, [new(" ", 1)]),
            "complexity-line" => new ComplexityBreakdown(2, 1, [new("if", 0)]),
            "complexity-column" => new ComplexityBreakdown(2, 1, [new("if", 1, 0)]),
            "complexity-too-many" => new ComplexityBreakdown(
                ComplexityBreakdown.MaxPoints + 2,
                15,
                [.. Enumerable.Repeat(new ComplexityPoint("if", 1, 1), ComplexityBreakdown.MaxPoints + 1)]),
            _ => throw new ArgumentOutOfRangeException(nameof(problem)),
        });

        var errors = AnalysisUploadValidator.Validate(new AnalysisUploadRequest("main", "a1a1a1a", [finding], []));

        Assert.Contains("findings[0].complexity", errors.Keys);
    }

    private static UploadedFinding Finding(ComplexityBreakdown complexity) => new(
        "csharp/cyclomatic-complexity",
        FindingKind.Sast,
        Severity.Low,
        "'M' has a cyclomatic complexity of 3.",
        "src/C.cs",
        Line: 4,
        Fingerprint.Compute("csharp/cyclomatic-complexity", "src/C.cs", "C.M", "(int a)").Value,
        HelpUri: null,
        Complexity: complexity);
}
