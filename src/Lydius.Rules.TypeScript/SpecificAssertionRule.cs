using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>expect(a.length).toBe(1)</c>, <c>expect(a === b).toBe(true)</c>, <c>expect(a.includes(b)).toBe(true)</c>:
/// another matcher shows the values when it fails.
/// </summary>
[LydiusRule(
    "typescript/specific-assertion",
    FindingKind.Sast,
    "Assertion with a better one",
    Severity.Info,
    "expect(a.length).toBe(1), expect(a === b).toBe(true), expect(a.includes(b)).toBe(true): another matcher shows the values when it fails.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5906",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class SpecificAssertionRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("function") is { Kind: "member_expression" } matcher && matcher.Field("object") is { Kind: "call_expression" } expectation && Ts.Callee(expectation) == "expect" && Ts.Args(expectation) is [{ } value] && Better(matcher.Field("property")!.Text, value, Ts.Args(node)) is { } better ? At(node, $"Use {better}, which shows the values when it fails.") : null;

    private static string? Better(string matcher, TsNode value, List<TsNode> args)
    {
        var isBoolean = matcher is "toBeTruthy" or "toBeFalsy" or "toBeTrue" or "toBeFalse" || matcher is "toBe" or "toEqual" or "toStrictEqual" && args is [{ Kind: "true" or "false" }];
        return value.Kind switch
        {
            "member_expression" when value.Field("property")?.Text == "length" && matcher is "toBe" or "toEqual" or "toStrictEqual" && value.Field("optional_chain") is null => "toHaveLength()",
            "binary_expression" when isBoolean && Ts.Op(value) is "===" or "!==" => "toBe()",
            "binary_expression" when isBoolean && Ts.Op(value) is "<" or ">" or "<=" or ">=" => "toBeGreaterThan() or toBeLessThan()",
            "binary_expression" when isBoolean && Ts.Op(value) == "instanceof" => "toBeInstanceOf()",
            "call_expression" when isBoolean && Calls.CalleeName(value) == "includes" => "toContain()",
            _ => null,
        };
    }
}
