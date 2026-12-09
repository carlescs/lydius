using Lydius.Api.Analyses;
using Lydius.Core.Contracts;
using Lydius.Core.Findings;

namespace Lydius.Api.Tests;

public sealed class ComplexityUploadValidationTests
{
    [Fact]
    public void ComplexityJson_round_trips_and_handles_null_and_legacy_payloads()
    {
        var breakdown = new ComplexityBreakdown(
            5,
            2,
            [new("if", 10, 5, 1), new("for", 12, 7, 2), new("switch arm", 14, null, 2)],
            Base: 0,
            Calculation: "Cognitive");

        var json = ComplexityJson.Serialize(breakdown);
        var restored = ComplexityJson.Deserialize(json);

        Assert.NotNull(json);
        Assert.Equal(breakdown, restored);
        Assert.Null(ComplexityJson.Serialize(null));
        Assert.Null(ComplexityJson.Deserialize(null));

        // Legacy blobs written before base, calculation, and weight existed still deserialize cleanly.
        var legacy = ComplexityJson.Deserialize("""{"complexity":3,"maximum":2,"points":[{"kind":"if","line":10,"column":5},{"kind":"&&","line":10,"column":12}]}""");
        Assert.NotNull(legacy);
        Assert.Equal(1, legacy.Base);
        Assert.Null(legacy.Calculation);
        Assert.Equal([new("if", 10, 5, 1), new("&&", 10, 12, 1)], legacy.Points);
    }

    [Fact]
    public void Accepts_valid_cyclomatic_and_cognitive_breakdowns()
    {
        var cyclomatic = Finding(new ComplexityBreakdown(3, 15, [new("if", 5, 9), new("||", 5, 16)], Base: 1, Calculation: "Cyclomatic"));
        var cognitive = Finding(new ComplexityBreakdown(4, 3, [new("if", 5, 9, 1), new("for", 7, 13, 2), new("recursion", 9, 17, 1)], Base: 0, Calculation: "Cognitive"));

        var errors = AnalysisUploadValidator.Validate(new AnalysisUploadRequest("main", "a1a1a1a", [cyclomatic, cognitive], []));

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
            "complexity-base" => new ComplexityBreakdown(2, 1, [new("if", 1)], Base: 2),
            "complexity-calculation" => new ComplexityBreakdown(2, 1, [new("if", 1)], Calculation: " "),
            "complexity-kind" => new ComplexityBreakdown(2, 1, [new(" ", 1)]),
            "complexity-line" => new ComplexityBreakdown(2, 1, [new("if", 0)]),
            "complexity-column" => new ComplexityBreakdown(2, 1, [new("if", 1, 0)]),
            "complexity-weight" => new ComplexityBreakdown(2, 1, [new("if", 1, 1, 0)]),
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
