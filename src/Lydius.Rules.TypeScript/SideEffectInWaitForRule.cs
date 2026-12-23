using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Clicks, typing and snapshots in the callback of <c>waitFor</c>: it may run many times.
/// </summary>
[LydiusRule(
    "typescript/side-effect-in-wait-for",
    FindingKind.Sast,
    "Action inside waitFor",
    Severity.Medium,
    "Clicks, typing and snapshots in the callback of waitFor: it may run many times.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-8985",
    Group = "Tests")]
public sealed class SideEffectInWaitForRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Root(node) is { } root && (root is "fireEvent" or "userEvent" || Calls.CalleeName(node) is "toMatchSnapshot" or "toMatchInlineSnapshot") && node.Ancestors().Any(a => a.Kind == "call_expression" && Ts.Callee(a) == "waitFor") ? At(node, "waitFor runs this again and again. Do it before, and only check inside.") : null;
}
