using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>Any(x =&gt; x == value)</c>: <c>Contains(value)</c> says it, and sets answer without a search.
/// </summary>
[LydiusRule(
    "csharp/any-instead-of-contains",
    FindingKind.Sast,
    "Any to look for one value",
    Severity.Info,
    "Any(x => x == value): Contains(value) says it, and sets answer without a search.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-6617",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class AnyInsteadOfContainsRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.CalledName(node) == "Any" && node.ArgumentList.Arguments is [{ Expression: SimpleLambdaExpressionSyntax { Body: BinaryExpressionSyntax { RawKind: (int)SyntaxKind.EqualsExpression } equals } lambda }]
            && Facts.IsMethodOf(Facts.Method(node, model, ct), "System.Linq.Enumerable") && lambda.Parameter.Identifier.ValueText is var name
            && (IsParameter(equals.Left, name) && !Uses(equals.Right, name) || IsParameter(equals.Right, name) && !Uses(equals.Left, name)) && Facts.TypeOf(equals.Left, model, ct) is { } type
            && SymbolEqualityComparer.Default.Equals(type, Facts.TypeOf(equals.Right, model, ct)) && (type.IsValueType || type.SpecialType == SpecialType.System_String)
            ? At(node, "Write Contains(…).")
            : null;

    private static bool IsParameter(ExpressionSyntax expression, string name) => expression is IdentifierNameSyntax id && id.Identifier.ValueText == name;

    private static bool Uses(ExpressionSyntax expression, string name) => expression.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(i => i.Identifier.ValueText == name);
}
