using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Parentheses directly inside parentheses.
/// </summary>
[LydiusRule(
    "csharp/redundant-parentheses",
    FindingKind.Sast,
    "Doubled parentheses",
    Severity.Info,
    "Parentheses directly inside parentheses.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-1110",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantParenthesesRule : CSharpNodeRule<ParenthesizedExpressionSyntax>
{
    protected override RuleMatch? Check(ParenthesizedExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Expression is ParenthesizedExpressionSyntax ? At(node, "One pair of parentheses is enough.") : null;
}
