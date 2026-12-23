using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>&amp;</c> and <c>|</c> between two bools: the right side runs even when the left decides, which breaks checks
/// such as <c>x != null &amp; x.Ok</c>.
/// </summary>
[LydiusRule(
    "csharp/non-short-circuit",
    FindingKind.Sast,
    "Both sides always evaluated",
    Severity.Medium,
    "& and | between two bools: the right side runs even when the left decides, which breaks checks such as x != null & x.Ok.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2178",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class NonShortCircuitRule : CSharpNodeRule<BinaryExpressionSyntax>
{
    protected override RuleMatch? Check(BinaryExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Kind() is SyntaxKind.BitwiseAndExpression or SyntaxKind.BitwiseOrExpression && Facts.TypeOf(node.Left, model, ct)?.SpecialType == SpecialType.System_Boolean
            && Facts.TypeOf(node.Right, model, ct)?.SpecialType == SpecialType.System_Boolean && Expressions.IsSideEffectFree(node.Right) && node.Right is not (IdentifierNameSyntax or LiteralExpressionSyntax)
            ? At(node, $"{node.OperatorToken.ValueText} evaluates its right side even when the left decides the result. Use {node.OperatorToken.ValueText}{node.OperatorToken.ValueText}.")
            : null;
}
