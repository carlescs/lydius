using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>if (a.match(/b/))</c>, where <c>/b/.test(a)</c> gives <c>true</c> or <c>false</c> and makes no array.
/// </summary>
[LydiusRule(
    "typescript/match-as-test",
    FindingKind.Sast,
    "match or exec only to know whether it matches",
    Severity.Info,
    "if (a.match(/b/)), where /b/.test(a) gives true or false and makes no array.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-7775",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class MatchAsTestRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        (Calls.CalleeName(node) == "match" && Ts.Args(node) is [{ Kind: "regex" }] || Calls.CalleeName(node) == "exec" && Calls.Receiver(node)?.Kind == "regex") && IsCondition(node) ? At(node, "Use test, which makes no array.") : null;

    private static bool IsCondition(TsNode node) => node.Parent switch
    {
        { Kind: "parenthesized_expression", Parent: { Kind: "if_statement" or "while_statement" } } => true,
        { Kind: "unary_expression" } not => Ts.Op(not) == "!",
        { Kind: "ternary_expression" } choice => choice.Field("condition")?.Equals(node) == true,
        { Kind: "call_expression" } => false,
        _ => false,
    };
}
