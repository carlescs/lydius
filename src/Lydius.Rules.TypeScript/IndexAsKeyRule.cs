using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>key={index}</c>: when the list is sorted or filtered, React mixes up its elements.
/// </summary>
[LydiusRule(
    "typescript/index-as-key",
    FindingKind.Sast,
    "Index used as key",
    Severity.Low,
    "key={index}: when the list is sorted or filtered, React mixes up its elements.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6479",
    Group = "React",
    IsCodeSmell = true)]
public sealed class IndexAsKeyRule() : TypeScriptNodeRule("jsx_attribute")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.NamedChildren.FirstOrDefault()?.Text == "key" && Jsx.ValueNode(node) is { } value && Indexed(value) is { } name && node.Ancestors().FirstOrDefault(a => Calls.IsFunction(a) && a.Parent is { Kind: "arguments", Parent: { } call } && Calls.CalleeName(call) is "map" or "flatMap" or "forEach") is { } callback && Ts.Parameters(callback) is [_, var index, ..] && Ts.ParameterName(index) == name
            ? At(node, "When the order changes, React mixes the elements up. Use an id of the item.")
            : null;

    private static string? Indexed(TsNode value) => value.Kind switch
    {
        "identifier" => value.Text,
        "call_expression" when Calls.CalleeName(value) == "toString" => Calls.Receiver(value)?.Text,
        "call_expression" when Ts.Callee(value) == "String" && Ts.Args(value) is [{ Kind: "identifier" } name] => name.Text,
        _ => null,
    };
}
