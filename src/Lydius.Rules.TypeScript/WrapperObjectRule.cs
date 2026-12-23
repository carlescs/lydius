using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>new String()</c>, <c>new Number()</c>, <c>new Boolean()</c>, and <c>String</c>, <c>Number</c>, <c>Boolean</c>,
/// <c>Object</c>-like types in place of the primitive ones.
/// </summary>
[LydiusRule(
    "typescript/wrapper-object",
    FindingKind.Sast,
    "Wrapper object instead of a primitive",
    Severity.Medium,
    "new String(), new Number(), new Boolean(), and String, Number, Boolean, Object-like types in place of the primitive ones.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1533",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class WrapperObjectRule() : TypeScriptNodeRule("new_expression", "type_identifier")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Kind == "new_expression")
        {
            return node.Field("constructor")?.Text is "String" or "Number" or "Boolean" ? At(node, "This makes an object, which is never equal to another and always true. Leave new out.") : null;
        }

        return node.Text is "String" or "Number" or "Boolean" or "Symbol" or "BigInt" && node.Parent?.Kind is not ("generic_type" or "class_declaration" or "interface_declaration" or "type_alias_declaration" or "nested_type_identifier") && !node.Tree.Nodes("class_declaration", "interface_declaration", "type_alias_declaration").Any(d => d.Field("name")?.Text == node.Text) && !node.Tree.Imports.ContainsKey(node.Text) ? At(node, $"This is the wrapper object's type. Write {node.Text.ToLowerInvariant()}.") : null;
    }
}
