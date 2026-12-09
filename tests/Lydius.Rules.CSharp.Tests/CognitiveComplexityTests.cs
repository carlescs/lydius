using Lydius.Analyzers.CSharp;
using Lydius.Analyzers.CSharp.Loading;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp.Tests;

public sealed class CognitiveComplexityTests
{
    private const string RuleId = CognitiveComplexityRule.RuleId;

    [Theory]
    [InlineData("", 0)]
    [InlineData("return;", 0)]
    [InlineData("if (b) { }", 1)]
    [InlineData("if (b) { } else if (c) { } else { }", 3)]
    [InlineData("if (b) { if (c) { } }", 3)]
    [InlineData("if (b) { } else if (c) { if (b) { } }", 4)]
    [InlineData("if (b) { } else { if (c) { } }", 4)]
    [InlineData("foreach (var i in new[] { 1 }) { } while (b) { } for (;;) { } do { } while (c);", 4)]
    [InlineData("while (b) { for (;;) { if (c) { } } }", 6)]
    [InlineData("switch (a) { case 1: break; case 2: case 3: break; default: break; }", 1)]
    [InlineData("if (b) { switch (a) { case 1: if (c) { } break; } }", 6)]
    [InlineData("var r = a switch { 1 => 10, 2 => 20, _ => 0 };", 1)]
    [InlineData("var r = a switch { 1 => b ? 1 : 2, _ => 0 };", 3)]
    [InlineData("var r = b ? 1 : 2;", 1)]
    [InlineData("var r = b ? (c ? 1 : 2) : 3;", 3)]
    [InlineData("var r = x ?? y;", 0)]
    [InlineData("x ??= y;", 0)]
    [InlineData("var r = x?.ToString();", 0)]
    [InlineData("try { } catch (System.IO.IOException) { } catch (System.Exception) { } finally { }", 2)]
    [InlineData("if (b) { try { } catch (System.Exception) { if (c) { } } }", 6)]
    [InlineData("goto done; done: return;", 1)]
    [InlineData("var r = b && c;", 1)]
    [InlineData("var r = b && c && b;", 1)]
    [InlineData("var r = b && c || b;", 2)]
    [InlineData("var r = (b && c) || b && c;", 3)]
    [InlineData("var r = a is 1 or 2 or 3;", 1)]
    [InlineData("var r = a is > 0 and < 10 or -1;", 2)]
    [InlineData("System.Func<int, int> f = n => n > 0 ? n : -n;", 2)]
    [InlineData("int Twice(int n) { if (n > 0) { return n; } return 0; }", 2)]
    public void Computes_cognitive_complexity(string body, int expected)
    {
        var method = Parse($"class C {{ void M(int a, bool b, bool c, int? x, int? y) {{ {body} }} }}");

        Assert.Equal(expected, CognitiveComplexity.Of(method));
    }

    [Fact]
    public void Counts_expression_bodied_members()
    {
        var method = Parse("class C { int M(bool b, bool c) => b && c ? 1 : 0; }");

        Assert.Equal(2, CognitiveComplexity.Of(method));
    }

    [Fact]
    public void Counts_direct_recursion_only_and_uses_semantic_model_when_available()
    {
        const string Code = """
            class C
            {
                int Factorial(int n) => n <= 1 ? 1 : n * Factorial(n - 1);
                int Factorial(int n, int acc) => n <= 1 ? acc : n;
                int CallsOverload(int n) => Factorial(n, 1);
                int CallsOther(Other o, int n) => o.Factorial(n);
            }
            class Other
            {
                public int Factorial(int n) => n;
            }
            """;

        var unit = SourceOnlyCompilation.Create([("Code.cs", Code)], TestContext.Current.CancellationToken);
        var tree = unit.Trees.Single();
        var model = unit.Compilation.GetSemanticModel(tree);
        var methods = tree.GetRoot(TestContext.Current.CancellationToken)
            .DescendantNodes()
            .OfType<MethodDeclarationSyntax>()
            .ToDictionary(m => ((TypeDeclarationSyntax)m.Parent!).Identifier.ValueText + "." + m.Identifier.ValueText + "/" + m.ParameterList.Parameters.Count);

        // ?: (+1) + direct recursion Factorial(n - 1) (+1) = 2
        Assert.Equal(2, CognitiveComplexity.Of(methods["C.Factorial/1"], model));
        // Calling a different overload is not direct recursion
        Assert.Equal(0, CognitiveComplexity.Of(methods["C.CallsOverload/1"], model));
        // Calling another class's method with the same name and arity is not direct recursion
        Assert.Equal(0, CognitiveComplexity.Of(methods["C.CallsOther/2"], model));
    }

    [Fact]
    public void Analyze_records_base_zero_calculation_and_weighted_points_in_source_order()
    {
        const string Code = """
            class C
            {
                int Compute(int a, bool b, bool c)
                {
                    if (b && c)
                    {
                        for (var i = 0; i < a; i++)
                        {
                            if (i > 2)
                            {
                                return Compute(a - 1, false, false);
                            }
                        }
                    }
                    else
                    {
                        return 0;
                    }
                    return -1;
                }
            }
            """;
        var unit = SourceOnlyCompilation.Create([("Code.cs", Code)], TestContext.Current.CancellationToken);
        var tree = unit.Trees.Single();
        var model = unit.Compilation.GetSemanticModel(tree);
        var method = tree.GetRoot(TestContext.Current.CancellationToken).DescendantNodes().OfType<MethodDeclarationSyntax>().First();

        var breakdown = CognitiveComplexity.Analyze(method, maximum: 5, model);

        Assert.Equal(5, breakdown.Maximum);
        Assert.Equal(0, breakdown.Base);
        Assert.Equal(CognitiveComplexity.Calculation, breakdown.Calculation);
        Assert.Equal(breakdown.Points.Sum(p => p.Weight), breakdown.Complexity);
        Assert.Equal(9, breakdown.Complexity);
        Assert.Equal(
            [
                ("if", 5, 9, 1),
                ("&&", 5, 15, 1),
                ("for", 7, 13, 2),
                ("if", 9, 17, 3),
                ("recursion", 11, 28, 1),
                ("else", 15, 9, 1),
            ],
            breakdown.Points.Select(p => (p.Kind, p.Line, p.Column ?? 0, p.Weight)));
    }

    [Fact]
    public void Reports_cognitive_complexity_when_configured_via_rule_parameters()
    {
        const string Code = """
            class C
            {
                void M(bool a, bool b, bool c)
                {
                    if (a)
                    {
                        if (b)
                        {
                            if (c) { }
                        }
                    }
                }
            }
            """;

        var findings = Analyze(Code, maximum: 5);

        var finding = Assert.Single(findings, f => f.RuleId == RuleId);
        Assert.Equal("'M' has a cognitive complexity of 6, above the maximum of 5. Split it into smaller methods.", finding.Message);
        Assert.NotNull(finding.Complexity);
        Assert.Equal((6, 5, 0, CognitiveComplexity.Calculation), (finding.Complexity.Complexity, finding.Complexity.Maximum, finding.Complexity.Base, finding.Complexity.Calculation));
        Assert.Equal([1, 2, 3], finding.Complexity.Points.Select(p => p.Weight));
    }

    [Fact]
    public void Rejects_a_negative_maximum() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new CognitiveComplexityRule(-1));

    [Fact]
    public void Uses_the_default_maximum_when_the_project_sets_none()
    {
        var rule = new CognitiveComplexityRule(new RuleParameters(RuleMetadata.Of(typeof(CognitiveComplexityRule)).Parameters, null));

        Assert.Equal(ComplexityRule.DefaultMaximum, rule.Maximum);
    }

    [Fact]
    public void Each_rule_has_its_own_maximum()
    {
        const string Code = "class C { void M(bool a, bool b) { if (a) { if (b) { } } } }";

        var cognitive = Analyze(Code, maximum: 2);

        Assert.Contains(cognitive, f => f.RuleId == RuleId);
        Assert.DoesNotContain(cognitive, f => f.RuleId == CyclomaticComplexityRule.RuleId);
    }

    private static MethodDeclarationSyntax Parse(string code) =>
        CSharpSyntaxTree.ParseText(code, cancellationToken: TestContext.Current.CancellationToken)
            .GetRoot(TestContext.Current.CancellationToken)
            .DescendantNodes().OfType<MethodDeclarationSyntax>().First();

    private static List<Finding> Analyze(string code, int? maximum)
    {
        var unit = SourceOnlyCompilation.Create([("Code.cs", code)], TestContext.Current.CancellationToken);
        var tree = unit.Trees.Single();
        return [.. new CSharpAnalyzer(TestRules.WithMaximum(RuleId, maximum)).Analyze(
            "Code.cs", tree.GetRoot(TestContext.Current.CancellationToken), unit.Compilation.GetSemanticModel(tree), TestContext.Current.CancellationToken)];
    }
}
