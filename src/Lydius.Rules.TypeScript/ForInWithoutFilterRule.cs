using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>for … in</c> loops that do not start with a check such as <c>Object.hasOwn</c>: they also visit what the
/// prototype has.
/// </summary>
[LydiusRule(
    "typescript/for-in-without-filter",
    FindingKind.Sast,
    "for in that also visits inherited properties",
    Severity.Low,
    "for … in loops that do not start with a check such as Object.hasOwn: they also visit what the prototype has.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1535",
    Group = "Reliability",
    EnabledByDefault = false)]
public sealed class ForInWithoutFilterRule() : TypeScriptNodeRule("for_in_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("operator")?.Text == "in" && node.Field("body") is { } body && (Ts.Statements(body) is not [var first, ..] || first.Kind != "if_statement") ? At(node, "This also visits inherited properties. Use Object.keys, or skip what is not the object's own.") : null;
}
