using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>for (let i = 0; i &lt; n; i--)</c>: the condition stays true.
/// </summary>
[LydiusRule(
    "typescript/wrong-loop-direction",
    FindingKind.Sast,
    "for loop that counts the wrong way",
    Severity.High,
    "for (let i = 0; i < n; i--): the condition stays true.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2251",
    Group = "Reliability")]
public sealed class WrongLoopDirectionRule() : TypeScriptNodeRule("for_statement")
{
    protected override TsRuleMatch? Check(TsNode node)
    {
        if (Ts.Inner(node.Field("condition")?.Kind == "expression_statement" ? node.Field("condition")!.NamedChildren.First() : node.Field("condition") ?? node) is { Kind: "binary_expression" } condition && condition.Field("left") is { Kind: "identifier" } counter
            && node.Field("increment") is { Kind: "update_expression" } step && step.Field("argument")?.Text == counter.Text
            && (Ts.Op(condition) is "<" or "<=" && Ts.Op(step) == "--" || Ts.Op(condition) is ">" or ">=" && Ts.Op(step) == "++") && node.Field("initializer") is { Kind: not "empty_statement" })
        {
            return At(step, $"{counter.Text} moves away from the limit, so the loop does not end as planned. Turn the step or the condition round.");
        }

        return null;
    }
}
