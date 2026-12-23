using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>const b = _.clone(a); b.c.d = 1</c>: the copy shares its nested objects, so <c>a</c> changes too. The same for
/// <c>{ ...a }</c>.
/// </summary>
[LydiusRule(
    "typescript/shallow-clone-mutated",
    FindingKind.Sast,
    "Change in a shallow copy",
    Severity.Medium,
    "const b = _.clone(a); b.c.d = 1: the copy shares its nested objects, so a changes too. The same for { ...a }.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-9135",
    Group = "Reliability")]
public sealed class ShallowCloneMutatedRule() : TypeScriptNodeRule("assignment_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Field("left") is { Kind: "member_expression" } left && left.Field("object") is { Kind: "member_expression" } nested && nested.Field("object") is { Kind: "identifier" } name && Ts.Declared(node.Tree, name.Text) is [{ } declared] && (declared.Kind == "variable_declarator" ? declared : declared.Parent) is { Kind: "variable_declarator" } declarator && declarator.Field("value") is { } value && IsShallow(value)
            && !node.Tree.Nodes("assignment_expression").Any(a => a.StartIndex < node.StartIndex && a.Field("left")?.Text == nested.Text) && !(value.Kind == "object" && value.NamedChildren.Any(c => c.Field("key")?.Text == nested.Field("property")?.Text)))
        {
            return At(node, $"The copy shares {nested.Field("property")?.Text} with the original, which changes too. Use structuredClone.");
        }

        return null;
    }

    private static bool IsShallow(TsNode value) => value.Kind == "call_expression" && Ts.Callee(value) is "_.clone" or "lodash.clone" or "clone" || value.Kind == "call_expression" && Ts.Callee(value) == "Object.assign" && Ts.Args(value) is [{ Text: "{}" }, _]
        || value.Kind == "object" && value.NamedChildren.FirstOrDefault()?.Kind == "spread_element";
}
