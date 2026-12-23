using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// <c>[Optional]</c> on <c>ref</c> and <c>out</c> parameters, <c>[DefaultParameterValue]</c> without
/// <c>[Optional]</c>, and <c>[DefaultValue]</c> on a parameter.
/// </summary>
[LydiusRule(
    "csharp/misused-parameter-attribute",
    FindingKind.Sast,
    "Attribute that does nothing on a parameter",
    Severity.Low,
    "[Optional] on ref and out parameters, [DefaultParameterValue] without [Optional], and [DefaultValue] on a parameter.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3447",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class MisusedParameterAttributeRule : CSharpNodeRule<ParameterSyntax>
{
    protected override RuleMatch? Check(ParameterSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (Facts.HasAttribute(node.AttributeLists, "Optional") && node.Modifiers.Any(m => m.IsKind(SyntaxKind.RefKeyword) || m.IsKind(SyntaxKind.OutKeyword)))
        {
            return At(node, "Callers cannot leave out a ref or out argument. Remove [Optional].");
        }

        if (Facts.HasAttribute(node.AttributeLists, "DefaultParameterValue") && !Facts.HasAttribute(node.AttributeLists, "Optional"))
        {
            return At(node, "Without [Optional] callers still have to pass it.");
        }

        return Facts.HasAttribute(node.AttributeLists, "DefaultValue") && node.Default is null && Facts.HasAttribute(node.AttributeLists, "Optional") ? At(node, "[DefaultValue] is for designers. Use [DefaultParameterValue], or = in the parameter.") : null;
    }
}
