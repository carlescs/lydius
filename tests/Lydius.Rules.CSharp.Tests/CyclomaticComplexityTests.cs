using Lydius.Analyzers.CSharp;
using Lydius.Analyzers.CSharp.Loading;
using Lydius.Core.Findings;
using Lydius.Rules.CSharp;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp.Tests;

public sealed class CyclomaticComplexityTests
{
    private const string RuleId = CyclomaticComplexityRule.RuleId;

    [Theory]
    [InlineData("", 1)]
    [InlineData("return;", 1)]
    [InlineData("if (b) { }", 2)]
    [InlineData("if (b) { } else if (c) { } else { }", 3)]
    [InlineData("foreach (var i in new[] { 1 }) { } while (b) { } for (;;) { } do { } while (c);", 5)]
    [InlineData("switch (a) { case 1: break; case 2: case 3: break; default: break; }", 4)]
    [InlineData("var r = a switch { 1 => 10, 2 => 20, _ => 0 };", 3)]
    [InlineData("var r = a switch { 1 => 10, var n when n > 5 => 20, _ => 0 };", 3)]
    [InlineData("var r = b ? 1 : 2;", 2)]
    [InlineData("var r = b && c || b;", 3)]
    [InlineData("var r = x ?? y;", 2)]
    [InlineData("x ??= y;", 2)]
    [InlineData("var r = x?.ToString();", 1)]
    [InlineData("try { } catch (System.IO.IOException) { } catch (System.Exception) { } finally { }", 3)]
    [InlineData("var r = a is 1 or 2 or 3;", 3)]
    [InlineData("var r = a is > 0 and < 10;", 2)]
    [InlineData("System.Func<int, int> f = n => n > 0 ? n : -n;", 2)]
    [InlineData("int Twice(int n) { if (n > 0) { return n; } return 0; }", 2)]
    public void Counts_one_plus_every_decision_point(string body, int expected)
    {
        var method = Parse($"class C {{ void M(int a, bool b, bool c, int? x, int? y) {{ {body} }} }}");

        Assert.Equal(expected, CyclomaticComplexity.Of(method));
    }

    [Fact]
    public void Counts_expression_bodied_members()
    {
        var method = Parse("class C { int M(bool b, bool c) => b && c ? 1 : 0; }");

        Assert.Equal(3, CyclomaticComplexity.Of(method));
    }

    [Fact]
    public void Reports_a_method_above_the_maximum_with_its_complexity()
    {
        var finding = Assert.Single(Analyze(Branches(4), maximum: 3), f => f.RuleId == RuleId);

        Assert.Equal(Severity.Low, finding.Severity);
        Assert.Equal("'M' has a cyclomatic complexity of 5, above the maximum of 3. Split it into smaller methods.", finding.Message);
        Assert.Equal(new Uri("https://en.wikipedia.org/wiki/Cyclomatic_complexity"), finding.HelpUri);
    }

    [Theory]
    [InlineData(5, 4, true)]
    [InlineData(5, 5, false)]
    [InlineData(5, 100, false)]
    [InlineData(1, 1, false)]
    public void The_maximum_is_the_highest_complexity_that_is_allowed(int complexity, int maximum, bool reported) =>
        Assert.Equal(reported, Analyze(Branches(complexity - 1), maximum).Any(f => f.RuleId == RuleId));

    [Fact]
    public void Uses_the_default_maximum_when_none_is_given()
    {
        Assert.Equal(15, ComplexityRule.DefaultMaximum);
        Assert.DoesNotContain(Analyze(Branches(14), maximum: null), f => f.RuleId == RuleId);
        Assert.Contains(Analyze(Branches(15), maximum: null), f => f.RuleId == RuleId);
    }

    [Fact]
    public void Checks_constructors_and_operators_and_names_them()
    {
        var findings = Analyze(
            "class C { C(bool b) { if (b) { } } public static C operator +(C l, C r) { if (l == r) { } return l; } }",
            maximum: 1);

        Assert.Equal(
            ["'C' has a cyclomatic complexity of 2, above the maximum of 1. Split it into smaller methods.",
             "'operator +' has a cyclomatic complexity of 2, above the maximum of 1. Split it into smaller methods."],
            findings.Where(f => f.RuleId == RuleId).Select(f => f.Message).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Counts_local_functions_and_lambdas_in_their_method_only()
    {
        var findings = Analyze(
            "class C { void M(bool b) { Local(); void Local() { if (b) { } } } void N() { } }", maximum: 1);

        var finding = Assert.Single(findings, f => f.RuleId == RuleId);
        Assert.Contains("'M'", finding.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Ignores_abstract_and_extern_methods()
    {
        Assert.DoesNotContain(
            Analyze("abstract class C { public abstract void M(); public static extern void N(); }", maximum: 1),
            f => f.RuleId == RuleId);
    }

    [Fact]
    public void Findings_keep_their_identity_when_the_body_changes_but_not_between_methods()
    {
        var first = Assert.Single(Analyze("class C { void M(int a) { if (a > 0) { } if (a > 1) { } } }", 1), f => f.RuleId == RuleId);
        var edited = Assert.Single(Analyze("class C { void M(int a) { if (a > 0) { a++; } if (a > 1) { } if (a > 2) { } } }", 1), f => f.RuleId == RuleId);
        var other = Analyze("class C { void M(int a) { if (a > 0) { } if (a > 1) { } } void N(int a) { if (a > 0) { } if (a > 1) { } } }", 1)
            .Where(f => f.RuleId == RuleId).ToList();

        Assert.Equal(first.Fingerprint, edited.Fingerprint);
        Assert.Equal(2, other.Select(f => f.Fingerprint).Distinct().Count());
    }

    [Fact]
    public void Rejects_a_negative_maximum() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new CyclomaticComplexityRule(-1));

    [Fact]
    public void Analyze_records_every_decision_point_in_source_order_with_line_and_column()
    {
        const string Code = """
            class C
            {
                int Compute(int a, bool b, int? x)
                {
                    if (b && x is > 0 and < 10)
                    {
                        var r = a switch { 1 => 10, _ => 0 };
                        return r > 0 ? r : (x ?? 0);
                    }
                    try
                    {
                        while (a > 0) { a--; }
                    }
                    catch (System.Exception)
                    {
                    }
                    finally
                    {
                    }
                    return x?.CompareTo(0) ?? 0;
                }
            }
            """;
        var method = Parse(Code);

        var breakdown = CyclomaticComplexity.Analyze(method, maximum: 5);

        Assert.Equal(5, breakdown.Maximum);
        Assert.Equal(1, breakdown.Base);
        Assert.Equal(CyclomaticComplexity.Calculation, breakdown.Calculation);
        Assert.Equal(1 + breakdown.Points.Count, breakdown.Complexity);
        Assert.Equal(
            [
                ("if", 5, 9),
                ("&&", 5, 15),
                ("and", 5, 27),
                ("switch arm", 7, 32),
                ("?:", 8, 26),
                ("??", 8, 35),
                ("while", 12, 13),
                ("catch", 14, 9),
                ("??", 20, 32),
            ],
            breakdown.Points.Select(p => (p.Kind, p.Line, p.Column ?? 0)));
    }

    [Fact]
    public void Attaches_full_method_snippet_lines_and_complexity_breakdown_while_keeping_location_on_parameters()
    {
        const string Code = """
            class C
            {
                void LongMethod(
                    int a,
                    bool b)
                {
                    if (a > 0) { }
                    if (b) { }
                }
            }
            """;

        var finding = Assert.Single(Analyze(Code, maximum: 2), f => f.RuleId == RuleId);

        Assert.Equal((3, 5), (finding.Location.StartLine, finding.Location.EndLine));
        Assert.Equal(new LineRange(3, 9), finding.SnippetLines);
        Assert.NotNull(finding.Complexity);
        Assert.Equal((3, 2, 1, CyclomaticComplexity.Calculation), (finding.Complexity.Complexity, finding.Complexity.Maximum, finding.Complexity.Base, finding.Complexity.Calculation));
        Assert.Equal(
            [new ComplexityPoint("if", 7, 9), new ComplexityPoint("if", 8, 9)],
            finding.Complexity.Points);
    }

    /// <summary>A method <c>M</c> whose complexity is <paramref name="decisions"/> + 1.</summary>
    private static string Branches(int decisions) =>
        "class C { void M(int a) { " + string.Concat(Enumerable.Repeat("if (a > 0) a++; ", decisions)) + "} }";

    private static MethodDeclarationSyntax Parse(string code) =>
        CSharpSyntaxTree.ParseText(code, cancellationToken: TestContext.Current.CancellationToken)
            .GetRoot(TestContext.Current.CancellationToken)
            .DescendantNodes().OfType<MethodDeclarationSyntax>().First();

    private static List<Finding> Analyze(string code, int? maximum)
    {
        var unit = SourceOnlyCompilation.Create([("Code.cs", code)]);
        var tree = unit.Trees.Single();
        return [.. new CSharpAnalyzer(TestRules.WithMaximum(RuleId, maximum)).Analyze(
            "Code.cs", tree.GetRoot(), unit.Compilation.GetSemanticModel(tree), TestContext.Current.CancellationToken)];
    }
}
