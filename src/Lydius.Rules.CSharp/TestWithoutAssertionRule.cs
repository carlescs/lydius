using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Test methods that call nothing named like an assertion (<c>Assert…</c>, <c>Should…</c>, <c>Verify…</c>,
/// <c>Expect…</c>) and check nothing.
/// </summary>
[LydiusRule(
    "csharp/test-without-assertion",
    FindingKind.Sast,
    "Test without an assertion",
    Severity.Low,
    "Test methods that call nothing named like an assertion (Assert…, Should…, Verify…, Expect…) and check nothing.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2699",
    Group = "Tests",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class TestWithoutAssertionRule : CSharpNodeRule<MethodDeclarationSyntax>
{
    protected override RuleMatch? Check(MethodDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.IsTest(node) && (node.Body is { Statements.Count: > 0 } || node.ExpressionBody is not null) && !Facts.HasAttribute(node.AttributeLists, "ExpectedException")
            && !node.DescendantNodes().OfType<SimpleNameSyntax>().Any(n => Words.Any(w => n.Identifier.ValueText.StartsWith(w, StringComparison.Ordinal))) && !node.DescendantNodes().Any(n => n is ThrowStatementSyntax)
            ? At(node, node.Identifier, $"{node.Identifier.ValueText} passes whatever the code does, as long as it does not throw. Assert the result.")
            : null;

    private static readonly string[] Words = ["Assert", "Should", "Verify", "Expect", "Fail", "Check", "Received", "DidNotReceive", "Approve"];
}
