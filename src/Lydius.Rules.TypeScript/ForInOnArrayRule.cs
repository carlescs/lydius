using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>for … in</c> over an array gives its indexes as text, and any property added to it.
/// </summary>
[LydiusRule(
    "typescript/for-in-on-array",
    FindingKind.Sast,
    "for in on an array",
    Severity.Medium,
    "for … in over an array gives its indexes as text, and any property added to it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4139",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class ForInOnArrayRule() : TypeScriptNodeRule("for_in_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("operator")?.Text == "in" && node.Field("right") is { } list && (list.Kind == "array" || list.Kind == "identifier" && node.Tree.Nodes("variable_declarator", "required_parameter").Where(d => (d.Field("name") ?? d.Field("pattern"))?.Text == list.Text).ToList() is [{ } only] && (only.Field("value")?.Kind == "array" || only.Field("type")?.Text.EndsWith("[]", StringComparison.Ordinal) == true))
            ? At(node, "This gives the indexes, as text. Use for … of.")
            : null;
}
