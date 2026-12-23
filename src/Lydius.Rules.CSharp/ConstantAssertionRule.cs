using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>Assert.True(true)</c>, <c>Assert.Equal(true, x)</c> and similar: the first checks nothing, the second reads
/// better as <c>Assert.True(x)</c>.
/// </summary>
[LydiusRule(
    "csharp/constant-assertion",
    FindingKind.Sast,
    "Assertion on a constant",
    Severity.Low,
    "Assert.True(true), Assert.Equal(true, x) and similar: the first checks nothing, the second reads better as Assert.True(x).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2701",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class ConstantAssertionRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.Receiver(node) is IdentifierNameSyntax { Identifier.ValueText: "Assert" } && node.ArgumentList.Arguments.FirstOrDefault()?.Expression is LiteralExpressionSyntax literal
            && (Facts.CalledName(node), literal.Kind()) is ("True" or "IsTrue" or "That", SyntaxKind.TrueLiteralExpression) or ("False" or "IsFalse", SyntaxKind.FalseLiteralExpression)
                or ("Equal" or "AreEqual" or "NotEqual" or "AreNotEqual" or "Same" or "AreSame", SyntaxKind.TrueLiteralExpression or SyntaxKind.FalseLiteralExpression)
            ? At(node, "Check the value itself with Assert.True or Assert.False; an assertion on a constant never fails.")
            : null;
}
