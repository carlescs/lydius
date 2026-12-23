using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Local arrays, maps and sets that code only adds to.
/// </summary>
[LydiusRule(
    "typescript/unused-collection",
    FindingKind.Sast,
    "Collection filled but never read",
    Severity.Low,
    "Local arrays, maps and sets that code only adds to.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-4030",
    Group = "Unused code",
    IsCodeSmell = true)]
public sealed class UnusedCollectionRule() : TypeScriptNodeRule("variable_declarator")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("name") is not { Kind: "identifier" } name || Calls.EnclosingFunction(node) is not { } function || node.Field("value") is not { } value || !(value.Kind == "array" || value.Kind == "new_expression" && value.Field("constructor")?.Text is "Map" or "Set" or "Array"))
        {
            return null;
        }

        var uses = function.Descendants().Where(n => n.Kind is "identifier" or "shorthand_property_identifier" && n.Text == name.Text && !n.Equals(name)).ToList();
        return uses.Count > 0 && uses.TrueForAll(u => u.Parent is { Kind: "member_expression" } member && member.Field("property")?.Text is "push" or "set" or "add" or "unshift" or "clear" or "delete" && member.Parent is { Kind: "call_expression", Parent.Kind: "expression_statement" })
            ? At(name, $"Nothing reads {name.Text}. Use it, or remove it.")
            : null;
    }
}
