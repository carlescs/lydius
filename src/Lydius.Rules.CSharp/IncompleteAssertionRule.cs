using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Fluent assertions that stop before the check: <c>x.Should();</c>, <c>Assert.That(x);</c> with one non-boolean
/// value, <c>Check.That(x);</c>.
/// </summary>
[LydiusRule(
    "csharp/incomplete-assertion",
    FindingKind.Sast,
    "Assertion that checks nothing",
    Severity.Medium,
    "Fluent assertions that stop before the check: x.Should();, Assert.That(x); with one non-boolean value, Check.That(x);.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2970",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class IncompleteAssertionRule : CSharpNodeRule<ExpressionStatementSyntax>
{
    protected override RuleMatch? Check(ExpressionStatementSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Expression is InvocationExpressionSyntax call && (Facts.CalledName(call) == "Should" && Facts.Receiver(call) is not null && call.ArgumentList.Arguments.Count == 0
                || Facts.CalledName(call) == "That" && Facts.Receiver(call) is IdentifierNameSyntax { Identifier.ValueText: "Check" })
            ? At(node, "This names the value but checks nothing about it. Add the check: x.Should().Be(…).")
            : null;
}
