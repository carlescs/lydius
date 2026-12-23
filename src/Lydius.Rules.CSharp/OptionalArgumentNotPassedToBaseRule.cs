using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Overrides that call the same base method without passing an optional parameter on: the base uses its default
/// instead of the caller's value.
/// </summary>
[LydiusRule(
    "csharp/optional-argument-not-passed-to-base",
    FindingKind.Sast,
    "Optional argument lost in a base call",
    Severity.Low,
    "Overrides that call the same base method without passing an optional parameter on: the base uses its default instead of the caller's value.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3466",
    Group = "Reliability")]
public sealed class OptionalArgumentNotPassedToBaseRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.Expression is not MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax } access
            || node.FirstAncestorOrSelf<MethodDeclarationSyntax>() is not { } method || !method.Has(SyntaxKind.OverrideKeyword)
            || method.Identifier.ValueText != access.Name.Identifier.ValueText || Facts.Method(node, model, ct) is not { } target)
        {
            return null;
        }

        var missing = target.Parameters.FirstOrDefault(p => p.IsOptional && p.Ordinal >= node.ArgumentList.Arguments.Count
            && !node.ArgumentList.Arguments.Any(a => a.NameColon?.Name.Identifier.ValueText == p.Name));
        return missing is not null && target.Parameters.Length == method.ParameterList.Parameters.Count
            ? At(node, $"This base call leaves out {missing.Name}, so the base method uses its default and not the value the caller gave. Pass it on.")
            : null;
    }
}
