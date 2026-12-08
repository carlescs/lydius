using Lydius.Analyzers.CSharp;
using Lydius.Analyzers.CSharp.Loading;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Rules.CSharp;

namespace Lydius.Rules.CSharp.Tests;

public sealed class NestedTernaryRuleTests
{
    private const string RuleId = "csharp/nested-ternary";

    [Fact]
    public void Reports_inner_ternary_with_low_severity_and_help_link()
    {
        const string Code = """
            class C
            {
                string Describe(bool vip, int score) =>
                    vip
                        ? "Platinum"
                        : score >= 100
                            ? "Gold"
                            : "Standard";
            }
            """;

        var finding = Assert.Single(Analyze(Code), f => f.RuleId == RuleId);

        Assert.Equal(Severity.Low, finding.Severity);
        Assert.Equal(6, finding.Location.StartLine);
        Assert.Equal(8, finding.Location.EndLine);
        Assert.Equal(new Uri("https://en.wikipedia.org/wiki/Ternary_conditional_operator"), finding.HelpUri);
        Assert.Contains("Nested ternary", finding.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Reports_each_nested_branch_and_chain_level()
    {
        var branched = Analyze("class C { int M(bool a, bool b, bool c) => a ? (b ? 1 : 2) : (c ? 3 : 4); }")
            .Where(f => f.RuleId == RuleId)
            .ToList();
        var chained = Analyze("class C { int M(bool a, bool b, bool c) => a ? 1 : b ? 2 : c ? 3 : 4; }")
            .Where(f => f.RuleId == RuleId)
            .ToList();

        Assert.Equal(2, branched.Count);
        Assert.Equal(2, chained.Count);
        Assert.Equal(2, chained.Select(f => f.Fingerprint).Distinct().Count());
    }

    [Fact]
    public void Ignores_ternaries_inside_lambdas_anonymous_methods_and_local_functions()
    {
        const string Code = """
            using System;
            class C
            {
                Func<int, int> Pick(bool flag) => flag
                    ? x => x > 0 ? 1 : 0
                    : delegate (int x) { return x < 0 ? -1 : 0; };

                int WithLocal(bool flag, int n)
                {
                    if (flag)
                    {
                        return flag ? Local(n) : 0;
                    }
                    return 0;

                    int Local(int v) => v > 0 ? v : -v;
                }
            }
            """;

        Assert.DoesNotContain(Analyze(Code), f => f.RuleId == RuleId);
    }

    [Fact]
    public void Detects_nested_ternary_in_linq_from_expression_but_ignores_query_body()
    {
        const string InFrom = """
            using System.Linq;
            class C
            {
                object M(bool a, bool b, int[] xs, int[] ys) =>
                    a ? (from x in (b ? xs : ys) select x) : xs;
            }
            """;
        const string InBody = """
            using System.Linq;
            class C
            {
                object M(bool a, int[] xs) =>
                    a ? (from x in xs where (x > 0 ? true : false) select x) : xs;
            }
            """;

        Assert.Single(Analyze(InFrom), f => f.RuleId == RuleId);
        Assert.DoesNotContain(Analyze(InBody), f => f.RuleId == RuleId);
    }

    [Fact]
    public async Task Allows_nested_ternary_when_suppressed_with_lydius_allow()
    {
        var root = Directory.CreateTempSubdirectory("lydius-ternary-").FullName;
        try
        {
            await File.WriteAllTextAsync(
                Path.Combine(root, "Code.cs"),
                """
                class C
                {
                    string M(bool a, bool b) =>
                        a ? "A"
                        // lydius:allow intentional short two-level fallback
                        : b ? "B" : "C";
                }
                """,
                TestContext.Current.CancellationToken);

            var result = await new CSharpAnalyzer(TestRules.All).ScanAsync(
                new Workspace(root), AnalyzerOptions.Default, TestContext.Current.CancellationToken);

            Assert.DoesNotContain(result.Findings, f => f.RuleId == RuleId);
            Assert.Equal(1, result.Allowed);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Keeps_fingerprint_when_outer_branch_changes()
    {
        var first = Assert.Single(Analyze("class C { int M(bool a, bool b) => a ? 1 : (b ? 2 : 3); }"), f => f.RuleId == RuleId);
        var edited = Assert.Single(Analyze("class C { int M(bool a, bool b) => a ? 100 : (b ? 2 : 3); }"), f => f.RuleId == RuleId);

        Assert.Equal(first.Fingerprint, edited.Fingerprint);
    }

    private static List<Finding> Analyze(string code)
    {
        var unit = SourceOnlyCompilation.Create([("Code.cs", code)]);
        var tree = unit.Trees.Single();
        return [.. new CSharpAnalyzer(TestRules.All).Analyze(
            "Code.cs", tree.GetRoot(), unit.Compilation.GetSemanticModel(tree), TestContext.Current.CancellationToken)];
    }
}
