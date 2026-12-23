using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Loops whose body always ends with <c>return</c>, <c>throw</c> or <c>break</c>.
/// </summary>
[LydiusRule(
    "typescript/single-iteration-loop",
    FindingKind.Sast,
    "Loop that runs once at most",
    Severity.Medium,
    "Loops whose body always ends with return, throw or break.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-1751",
    Group = "Reliability")]
public sealed class SingleIterationLoopRule() : TypeScriptNodeRule("for_statement", "for_in_statement", "while_statement", "do_statement")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("body") is { Kind: "statement_block" } body && Ts.Statements(body) is [.., { Kind: "return_statement" or "throw_statement" or "break_statement" } last] && !(node.Kind == "for_in_statement" && last.Kind == "return_statement")
            && !Ts.Own(body).Any(n => n.Kind == "continue_statement")
            ? At(last, "This always leaves the loop in its first round. Use if, or put a condition on it.")
            : null;
}
