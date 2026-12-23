using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>(List&lt;int&gt;)collection</c>: it breaks when somebody passes another implementation.
/// </summary>
[LydiusRule(
    "csharp/cast-to-implementation",
    FindingKind.Sast,
    "Interface cast to a class",
    Severity.Info,
    "(List<int>)collection: it breaks when somebody passes another implementation.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3215",
    Group = "Design",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class CastToImplementationRule : CSharpNodeRule<CastExpressionSyntax>
{
    protected override RuleMatch? Check(CastExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        model.GetTypeInfo(node.Expression, ct).Type is { TypeKind: TypeKind.Interface, SpecialType: SpecialType.None } from && model.GetTypeInfo(node.Type, ct).Type is { TypeKind: TypeKind.Class, SpecialType: SpecialType.None } to && from.Locations.Any(l => l.IsInSource) ? At(node, $"It breaks for other kinds of {from.Name}. Add what is missing to the interface, or take a {to.Name}.") : null;
}
