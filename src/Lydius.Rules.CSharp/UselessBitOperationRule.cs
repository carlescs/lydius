using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>x | 0</c>, <c>x ^ 0</c>, <c>x &amp; -1</c> and <c>x &amp; 0</c>: the result is <c>x</c> or zero, whatever the
/// value.
/// </summary>
[LydiusRule(
    "csharp/useless-bit-operation",
    FindingKind.Sast,
    "Bit operation without effect",
    Severity.Low,
    "x | 0, x ^ 0, x & -1 and x & 0: the result is x or zero, whatever the value.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2437",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class UselessBitOperationRule : CSharpNodeRule<BinaryExpressionSyntax>
{
    protected override RuleMatch? Check(BinaryExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        (node.Kind(), Expressions.IntegerConstant(node.Right, model, ct)) is (SyntaxKind.BitwiseOrExpression or SyntaxKind.ExclusiveOrExpression, 0) or (SyntaxKind.BitwiseAndExpression, 0 or -1)
            && node.Right is LiteralExpressionSyntax or PrefixUnaryExpressionSyntax && !model.GetConstantValue(node.Left, ct).HasValue
            ? At(node, "This operation always gives the same result. Remove it, or fix the mask.")
            : null;
}
