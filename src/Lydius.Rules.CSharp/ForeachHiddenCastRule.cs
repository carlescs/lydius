using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>foreach</c> variables of a more specific type than the elements: the loop casts each element and can throw at
/// run time.
/// </summary>
[LydiusRule(
    "csharp/foreach-hidden-cast",
    FindingKind.Sast,
    "Hidden cast in a foreach",
    Severity.Medium,
    "foreach variables of a more specific type than the elements: the loop casts each element and can throw at run time.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3217",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class ForeachHiddenCastRule : CSharpNodeRule<ForEachStatementSyntax>
{
    protected override RuleMatch? Check(ForEachStatementSyntax node, SemanticModel model, CancellationToken ct) =>
        !node.Type.IsVar && model.GetForEachStatementInfo(node) is { ElementType: { TypeKind: not TypeKind.Error, SpecialType: not SpecialType.System_Object } element, ElementConversion: { IsExplicit: true, IsUserDefined: false } }
            ? At(node.Type, $"The elements are {element.Name}, so this casts each one and can throw. Use OfType<{node.Type}>(), or var.")
            : null;
}
