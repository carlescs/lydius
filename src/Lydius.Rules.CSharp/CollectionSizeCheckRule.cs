using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Comparisons of a collection's size with zero that can only go one way (CWE-571, CWE-570): <c>Count &gt;= 0</c> and
/// <c>Length &gt;= 0</c> are always true, <c>Count &lt; 0</c> always false, as sizes are never negative. Usually
/// <c>&gt; 0</c> or <c>== 0</c> was meant. Covers <c>Count</c>, <c>Length</c>, <c>LongLength</c> and the
/// <c>Count()</c>/<c>LongCount()</c> extension methods.
/// </summary>
[LydiusRule(
    "csharp/collection-size-check",
    FindingKind.Sast,
    "Pointless size check",
    Severity.Medium,
    "Count, Length and Count() compared with zero so that the result is always true or always false.",
    HelpUri = "https://cwe.mitre.org/data/definitions/571.html",
    Group = "Reliability")]
public sealed class CollectionSizeCheckRule : ICSharpRule
{
    public IEnumerable<RuleMatch> Analyze(SyntaxNode root, SemanticModel model, CancellationToken ct)
    {
        foreach (var binary in root.DescendantNodes().OfType<BinaryExpressionSyntax>())
        {
            ct.ThrowIfCancellationRequested();
            var always = Always(binary, model, ct);
            if (always is { } value)
            {
                yield return new RuleMatch(
                    binary,
                    $"'{binary}' is always {(value ? "true" : "false")}: a size is never negative (CWE-{(value ? 571 : 570)}). Check whether '> 0' or '== 0' was meant.");
            }
        }
    }

    /// <summary>The fixed result of comparing a size with zero, or null when the comparison can go either way.</summary>
    private static bool? Always(BinaryExpressionSyntax binary, SemanticModel model, CancellationToken ct)
    {
        // Put the size on the left: 0 <= size reads as size >= 0.
        var sizeOnLeft = IsSize(binary.Left, model, ct) && IsZero(binary.Right, model, ct);
        var sizeOnRight = !sizeOnLeft && IsZero(binary.Left, model, ct) && IsSize(binary.Right, model, ct);
        if (!sizeOnLeft && !sizeOnRight)
        {
            return null;
        }

        var kind = sizeOnLeft ? binary.Kind() : Mirror(binary.Kind());
        return kind switch
        {
            SyntaxKind.GreaterThanOrEqualExpression => true,
            SyntaxKind.LessThanExpression => false,
            _ => null,
        };
    }

    private static SyntaxKind Mirror(SyntaxKind kind) => kind switch
    {
        SyntaxKind.LessThanOrEqualExpression => SyntaxKind.GreaterThanOrEqualExpression,
        SyntaxKind.GreaterThanExpression => SyntaxKind.LessThanExpression,
        _ => SyntaxKind.None,
    };

    private static bool IsZero(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        Expressions.IntegerConstant(expression, model, ct) == 0;

    private static bool IsSize(ExpressionSyntax expression, SemanticModel model, CancellationToken ct)
    {
        expression = Expressions.Unwrap(expression);
        var name = expression switch
        {
            MemberAccessExpressionSyntax m => m.Name.Identifier.ValueText,
            MemberBindingExpressionSyntax b => b.Name.Identifier.ValueText,
            InvocationExpressionSyntax { ArgumentList.Arguments.Count: 0 } i => Expressions.NameOf(i.Expression) is "Count" or "LongCount" ? "Count()" : null,
            _ => null,
        };
        if (name is not ("Count" or "Length" or "LongLength" or "Count()"))
        {
            return false;
        }

        // Only integer sizes: a custom Count property of another type is not a size.
        return model.GetTypeInfo(expression, ct).Type is not { } type || type.TypeKind == TypeKind.Error
            || type.SpecialType is SpecialType.System_Int32 or SpecialType.System_Int64;
    }
}
