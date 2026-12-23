using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>x % 2 == 1</c> on a signed number: the remainder of a negative odd number is -1.
/// </summary>
[LydiusRule(
    "csharp/modulus-equality",
    FindingKind.Sast,
    "Odd check that fails for negative numbers",
    Severity.Medium,
    "x % 2 == 1 on a signed number: the remainder of a negative odd number is -1.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2197",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class ModulusEqualityRule : CSharpNodeRule<BinaryExpressionSyntax>
{
    protected override RuleMatch? Check(BinaryExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Kind() is SyntaxKind.EqualsExpression && Expressions.Unwrap(node.Left) is BinaryExpressionSyntax { RawKind: (int)SyntaxKind.ModuloExpression } remainder
            && Expressions.IntegerConstant(node.Right, model, ct) is { } value && value != 0
            && Facts.TypeOf(remainder.Left, model, ct)?.SpecialType is SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Int16 or SpecialType.System_SByte
            && Expressions.NameOf(remainder.Left) is not ("Count" or "Length") && Expressions.IntegerConstant(remainder.Right, model, ct) == 2
            ? At(node, "For a negative odd number the remainder is -1, so this is false. Compare with != 0.")
            : null;
}
