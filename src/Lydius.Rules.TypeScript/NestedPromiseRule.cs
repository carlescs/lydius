using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// A <c>.then(…)</c> in the callback of another <c>.then(…)</c> whose result is returned: the chain can stay flat.
/// </summary>
[LydiusRule(
    "typescript/nested-promise",
    FindingKind.Sast,
    "then inside then",
    Severity.Low,
    "A .then(…) in the callback of another .then(…) whose result is returned: the chain can stay flat.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-9381",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class NestedPromiseRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) == "then" && Calls.EnclosingFunction(node) is { } callback && callback.Parent is { Kind: "arguments", Parent: { } outer } && Calls.CalleeName(outer) == "then" && (node.Parent?.Kind == "return_statement" || node.Equals(callback.Field("body")))
            && Ts.Args(node).FirstOrDefault() is { } inner && !(Calls.IsFunction(inner) && Ts.Parameters(callback).Select(Ts.ParameterName).OfType<string>().Any(p => inner.Descendants("identifier").Any(i => i.Text == p)))
            ? At(node, "Return the promise and go on with .then() outside, or use await.")
            : null;
}
