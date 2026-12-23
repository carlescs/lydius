using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// A <c>const</c> array that the file only calls <c>includes</c> on: a <c>Set</c> finds it at once.
/// </summary>
[LydiusRule(
    "typescript/array-as-set",
    FindingKind.Sast,
    "Constant array only asked whether it has something",
    Severity.Info,
    "A const array that the file only calls includes on: a Set finds it at once.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7776",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ArrayAsSetRule() : TypeScriptNodeRule("variable_declarator")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent is { Kind: "lexical_declaration", Parent: { Kind: "program" } } && node.Field("name") is { Kind: "identifier" } name && node.Field("value") is { Kind: "array" } list && list.NamedChildren.Count(c => c.Kind != "comment") > 4 && node.Tree.Nodes("identifier").Where(i => i.Text == name.Text && !i.Equals(name)).ToList() is { Count: > 0 } uses && uses.TrueForAll(u => u.Parent is { Kind: "member_expression", Parent.Kind: "call_expression" } member && member.Field("property")?.Text == "includes") ? At(node, "Make it a Set, and use has.") : null;
}
