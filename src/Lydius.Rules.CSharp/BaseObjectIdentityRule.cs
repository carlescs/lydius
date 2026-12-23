using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>base.Equals</c> and <c>base.GetHashCode</c> called in an override whose base class is <c>object</c>: they
/// compare references, not values.
/// </summary>
[LydiusRule(
    "csharp/base-object-identity",
    FindingKind.Sast,
    "base.Equals or base.GetHashCode of object",
    Severity.Low,
    "base.Equals and base.GetHashCode called in an override whose base class is object: they compare references, not values.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3249",
    Group = "Reliability")]
public sealed class BaseObjectIdentityRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Expression is MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax, Name.Identifier.ValueText: "Equals" or "GetHashCode" } access
            && node.FirstAncestorOrSelf<MethodDeclarationSyntax>() is { } method && method.Identifier.ValueText == access.Name.Identifier.ValueText
            && method.Has(SyntaxKind.OverrideKeyword) && !IsOnlyStatement(node, method)
            && Facts.Method(node, model, ct) is { ContainingType.SpecialType: SpecialType.System_Object }
            ? At(node, $"The base class is object, so base.{access.Name.Identifier.ValueText} uses the object's identity, not its values. Combine the values of the fields instead.")
            : null;

    /// <summary>An override that only calls its base changes nothing; <c>csharp/useless-override</c> reports it.</summary>
    private static bool IsOnlyStatement(InvocationExpressionSyntax call, MethodDeclarationSyntax method) =>
        method.ExpressionBody?.Expression == call || method.Body?.Statements.Count == 1 && call.Parent is ReturnStatementSyntax;
}
