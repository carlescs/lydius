using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>[...(a ? [b] : '')]</c>: an empty string instead of an empty array only works by accident.
/// </summary>
[LydiusRule(
    "typescript/mixed-spread-types",
    FindingKind.Sast,
    "Spread of an array or something else",
    Severity.Info,
    "[...(a ? [b] : '')]: an empty string instead of an empty array only works by accident.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7720",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class MixedSpreadTypesRule() : TypeScriptNodeRule("spread_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent?.Kind == "array" && node.NamedChildren.FirstOrDefault() is { } value && Ts.Inner(value) is { Kind: "ternary_expression" } choice && choice.Field("consequence") is { } yes && choice.Field("alternative") is { } no && (yes.Kind == "array" && no.Kind is "string" or "null" or "undefined" or "object" || no.Kind == "array" && yes.Kind is "string" or "null" or "undefined" or "object") ? At(node, "Use [] for nothing, like the other branch.") : null;
}
