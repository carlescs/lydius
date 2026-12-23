using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>[...[a, b]]</c>, <c>{ ...{ a } }</c>, <c>new Set([...a])</c> and <c>[...a.map(b)]</c>.
/// </summary>
[LydiusRule(
    "typescript/useless-spread",
    FindingKind.Sast,
    "Spread that copies for nothing",
    Severity.Info,
    "[...[a, b]], { ...{ a } }, new Set([...a]) and [...a.map(b)].",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7747",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class UselessSpreadRule() : TypeScriptNodeRule("spread_element")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.NamedChildren.FirstOrDefault() is { } value && node.Parent is { } parent && (value.Kind == "array" && parent.Kind is "array" or "arguments" || value.Kind == "object" && parent.Kind == "object"
                || parent.Kind == "array" && parent.NamedChildren.Count(c => c.Kind != "comment") == 1 && (parent.Parent is { Kind: "arguments", Parent: { Kind: "new_expression" } made } && Ts.Callee(made) is "Set" or "Map" or "WeakSet" or "WeakMap"
                    || value.Kind == "call_expression" && Calls.CalleeName(value) is "map" or "filter" or "flatMap" or "concat" && Calls.Receiver(value)?.Kind is "array" or "identifier" && Ts.Callback(value) is not null)) ? At(node, "It copies what is thrown away. Use the value itself.") : null;
}
