using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// `<c>toMatchInlineSnapshot(</c>…${value}…<c>)</c>`: the runner cannot update it.
/// </summary>
[LydiusRule(
    "typescript/interpolated-snapshot",
    FindingKind.Sast,
    "Inline snapshot with values filled in",
    Severity.Low,
    "toMatchInlineSnapshot(…${value}…): the runner cannot update it.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-8967",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class InterpolatedSnapshotRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) is "toMatchInlineSnapshot" or "toThrowErrorMatchingInlineSnapshot" && Ts.Args(node).Find(a => a.Kind == "template_string" && a.NamedChildren.Any(c => c.Kind == "template_substitution")) is { } snapshot ? At(snapshot, "The runner cannot update this. Use a fixed text, or property matchers.") : null;
}
