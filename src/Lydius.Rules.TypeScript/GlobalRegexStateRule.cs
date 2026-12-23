using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>test</c> on a constant with the <c>g</c> flag: it goes on from its last match, so the answer changes from call
/// to call; and <c>exec</c> on a <c>/g</c> literal in a loop, which never ends.
/// </summary>
[LydiusRule(
    "typescript/global-regex-state",
    FindingKind.Sast,
    "Global regex tested again and again",
    Severity.Medium,
    "test on a constant with the g flag: it goes on from its last match, so the answer changes from call to call; and exec on a /g literal in a loop, which never ends.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6351",
    Group = "Reliability")]
public sealed class GlobalRegexStateRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Calls.CalleeName(node) is ("test" or "exec") and var name && Calls.Receiver(node) is { } receiver
            && (receiver.Kind == "regex" ? name == "exec" && Regexes.Flags(receiver).Contains('g', StringComparison.Ordinal) && node.Ancestors().TakeWhile(a => a.Kind != "statement_block").Any(a => a.Kind == "while_statement")
                : name == "test" && Regexes.Of(receiver) is { } regex && Regexes.Flags(regex) is var flags && (flags.Contains('g', StringComparison.Ordinal) || flags.Contains('y', StringComparison.Ordinal)) && !node.Tree.Nodes("member_expression").Any(m => m.Field("property")?.Text == "lastIndex" && m.Field("object")?.Text == receiver.Text)))
        {
            return At(node, name == "test" ? "With g, the regex remembers where it stopped, so the next test can fail. Leave the flag out." : "Each round makes a new regex that starts over, so this never ends. Keep it in a constant.");
        }

        return null;
    }
}
