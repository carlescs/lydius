using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>(a?.b).c</c>, <c>new (a?.B)()</c>, <c>[...a?.b]</c> and <c>const { c } = a?.b</c>: they throw when the chain
/// gives <c>undefined</c>.
/// </summary>
[LydiusRule(
    "typescript/optional-chain-then-use",
    FindingKind.Sast,
    "Optional chain whose result is used as if it were there",
    Severity.Medium,
    "(a?.b).c, new (a?.B)(), [...a?.b] and const { c } = a?.b: they throw when the chain gives undefined.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6523",
    Group = "Reliability")]
public sealed class OptionalChainThenUseRule() : TypeScriptNodeRule("parenthesized_expression", "spread_element", "variable_declarator", "new_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (node.Kind switch
        {
            "parenthesized_expression" => IsChain(Ts.Inner(node)) && node.Parent is { Kind: "member_expression" or "call_expression" } parent && node.Equals(parent.Field("object") ?? parent.Field("function")) && parent.Field("optional_chain") is null && !parent.Children.Any(c => c.Kind is "?." or "optional_chain"),
            "spread_element" => node.Parent?.Kind is "array" or "arguments" && IsChain(node.NamedChildren.FirstOrDefault()),
            "variable_declarator" => node.Field("name")?.Kind is "object_pattern" or "array_pattern" && IsChain(node.Field("value")),
            _ => IsChain(node.Field("constructor") is { } type ? Ts.Inner(type) : null),
        })
        {
            return At(node, "The ?. may give undefined, and this throws then. Give a default with ??, or check first.");
        }

        return null;
    }

    private static bool IsChain(TsNode? node)
    {
        for (var current = node; current is { Kind: "member_expression" or "call_expression" or "subscript_expression" }; current = current.Field("object") ?? current.Field("function"))
        {
            if (current.Field("optional_chain") is not null || current.Children.Any(c => c.Kind is "?." or "optional_chain"))
            {
                return true;
            }
        }

        return false;
    }
}
