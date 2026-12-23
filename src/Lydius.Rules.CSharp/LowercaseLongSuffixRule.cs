using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>10l</c>: the letter looks like the digit 1.
/// </summary>
[LydiusRule(
    "csharp/lowercase-long-suffix",
    FindingKind.Sast,
    "Lowercase l suffix",
    Severity.Low,
    "10l: the letter looks like the digit 1.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-818",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class LowercaseLongSuffixRule : CSharpNodeRule<LiteralExpressionSyntax>
{
    protected override RuleMatch? Check(LiteralExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.IsKind(SyntaxKind.NumericLiteralExpression) && node.Token.Text.EndsWith('l') ? At(node, "l looks like 1. Write L.") : null;
}
