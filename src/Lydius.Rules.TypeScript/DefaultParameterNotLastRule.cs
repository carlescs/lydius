using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Parameters with a default value followed by one without: callers must pass <c>undefined</c> to get it.
/// </summary>
[LydiusRule(
    "typescript/default-parameter-not-last",
    FindingKind.Sast,
    "Default value before a required parameter",
    Severity.Low,
    "Parameters with a default value followed by one without: callers must pass undefined to get it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1788",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class DefaultParameterNotLastRule() : TypeScriptNodeRule("assignment_pattern", "required_parameter")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent is { Kind: "formal_parameters" } list && (node.Kind == "assignment_pattern" || node.Field("value") is not null) && list.NamedChildren.SkipWhile(p => !p.Equals(node)).Skip(1).Any(p => p.Kind is "identifier" || p.Kind == "required_parameter" && p.Field("value") is null && p.Field("pattern")?.Kind != "rest_pattern")
            && !(list.NamedChildren.First().Equals(node) && node.Parent.Parent?.Field("name")?.Text.EndsWith("educer", StringComparison.Ordinal) == true)
            ? At(node, "Callers have to pass undefined to get this default. Move it to the end.")
            : null;
}
