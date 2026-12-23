using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>M(new[] { a, b })</c> where <c>M(a, b)</c> does the same.
/// </summary>
[LydiusRule(
    "csharp/redundant-params-array",
    FindingKind.Sast,
    "Array created for a params parameter",
    Severity.Info,
    "M(new[] { a, b }) where M(a, b) does the same.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3878",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantParamsArrayRule : CSharpNodeRule<ArgumentSyntax>
{
    protected override RuleMatch? Check(ArgumentSyntax node, SemanticModel model, CancellationToken ct) =>
        node.Expression is ArrayCreationExpressionSyntax { Initializer.Expressions.Count: > 0 } or ImplicitArrayCreationExpressionSyntax { Initializer.Expressions.Count: > 0 } && node.NameColon is null && node.Parent is ArgumentListSyntax { Parent: InvocationExpressionSyntax call } list && list.Arguments.Last() == node
            && Facts.Method(call, model, ct) is { } method && list.Arguments.Count == method.Parameters.Length && method.Parameters[^1] is { IsParams: true, Type: IArrayTypeSymbol { ElementType.SpecialType: not SpecialType.System_Object } }
            ? At(node, "The compiler builds this array itself. Pass the values.")
            : null;
}
