using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Bitwise operators (<c>|</c>, <c>&amp;</c>, <c>^</c>, <c>~</c>, <c>|=</c>, <c>&amp;=</c>, <c>^=</c>)
/// on an <c>enum</c> without <c>[Flags]</c> combine values that were not designed as bit masks.
/// </summary>
[LydiusRule(
    "csharp/non-flags-enum-bitwise",
    FindingKind.Sast,
    "Bitwise operation on non-flags enum",
    Severity.Medium,
    "Bitwise operators used on enum types that are not decorated with [Flags].",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3265",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class NonFlagsEnumBitwiseRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var node in root.DescendantNodes())
        {
            ct.ThrowIfCancellationRequested();
            if (node is BinaryExpressionSyntax binary && IsBitwiseBinary(binary.Kind()))
            {
                if (NonFlagsEnum(binary.Left, model, ct) is { } enumType)
                {
                    yield return Match(binary, enumType);
                }
            }
            else if (node is AssignmentExpressionSyntax assign && IsBitwiseAssignment(assign.Kind()))
            {
                if (NonFlagsEnum(assign.Left, model, ct) is { } enumType)
                {
                    yield return Match(assign, enumType);
                }
            }
            else if (node is PrefixUnaryExpressionSyntax unary && unary.IsKind(SyntaxKind.BitwiseNotExpression))
            {
                if (NonFlagsEnum(unary.Operand, model, ct) is { } enumType)
                {
                    yield return Match(unary, enumType);
                }
            }
        }
    }

    private static RuleMatch Match(SyntaxNode node, INamedTypeSymbol enumType) => new(
        node,
        $"Enum '{enumType.Name}' is not marked with [Flags]; avoid bitwise operations on non-flags enums.");

    private static bool IsBitwiseBinary(SyntaxKind kind) => kind is
        SyntaxKind.BitwiseOrExpression or SyntaxKind.BitwiseAndExpression or SyntaxKind.ExclusiveOrExpression;

    private static bool IsBitwiseAssignment(SyntaxKind kind) => kind is
        SyntaxKind.OrAssignmentExpression or SyntaxKind.AndAssignmentExpression or SyntaxKind.ExclusiveOrAssignmentExpression;

    private static INamedTypeSymbol? NonFlagsEnum(ExpressionSyntax expr, SemanticModel model, CancellationToken ct)
    {
        if (model.GetTypeInfo(expr, ct).Type is not INamedTypeSymbol { TypeKind: TypeKind.Enum } type)
        {
            return null;
        }

        return HasFlagsAttribute(type) ? null : type;
    }

    private static bool HasFlagsAttribute(INamedTypeSymbol type) =>
        type.GetAttributes().Any(a => a.AttributeClass is { Name: "FlagsAttribute", ContainingNamespace.Name: "System" });
}
