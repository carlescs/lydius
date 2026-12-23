using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>s == ""</c> and <c>s.Equals("")</c>: <c>string.IsNullOrEmpty</c> says it, and covers <c>null</c>.
/// </summary>
[LydiusRule(
    "csharp/empty-string-comparison",
    FindingKind.Sast,
    "String compared with the empty string",
    Severity.Info,
    "s == \"\" and s.Equals(\"\"): string.IsNullOrEmpty says it, and covers null.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3256",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class EmptyStringComparisonRule : CSharpNodeRule<ExpressionSyntax>
{
    protected override RuleMatch? Check(ExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node switch
        {
            BinaryExpressionSyntax { RawKind: (int)SyntaxKind.EqualsExpression or (int)SyntaxKind.NotEqualsExpression } comparison when IsEmpty(comparison.Left, model, ct) || IsEmpty(comparison.Right, model, ct) => At(node, "Use string.IsNullOrEmpty."),
            InvocationExpressionSyntax { ArgumentList.Arguments: [{ } only] } call when Facts.CalledName(call) == "Equals" && IsEmpty(only.Expression, model, ct) => At(node, "Use string.IsNullOrEmpty."),
            _ => null,
        };

    private static bool IsEmpty(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        model.GetConstantValue(expression, ct) is { HasValue: true, Value: string { Length: 0 } } || expression.ToString() is "string.Empty" or "String.Empty";
}
