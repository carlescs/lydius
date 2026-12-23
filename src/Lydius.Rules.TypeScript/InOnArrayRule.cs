using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>value in [ … ]</c> tests the indexes, not the elements.
/// </summary>
[LydiusRule(
    "typescript/in-on-array",
    FindingKind.Sast,
    "in on an array",
    Severity.Medium,
    "value in [ … ] tests the indexes, not the elements.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4619",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class InOnArrayRule() : TypeScriptNodeRule("binary_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Op(node) == "in" && node.Field("right") is { } list && (list.Kind == "array" || list.Kind == "identifier" && node.Tree.Nodes("variable_declarator", "required_parameter").Where(d => (d.Field("name") ?? d.Field("pattern"))?.Text == list.Text).ToList() is [{ } only] && only.Field("value")?.Kind == "array") ? At(node, "This tests the indexes, not the elements. Use includes().") : null;
}
