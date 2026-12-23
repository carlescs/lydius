using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>fireEvent.click(screen.findBy…())</c> without <c>await</c>: the event has no element.
/// </summary>
[LydiusRule(
    "typescript/promise-to-fire-event",
    FindingKind.Sast,
    "Promise given to fireEvent",
    Severity.High,
    "fireEvent.click(screen.findBy…()) without await: the event has no element.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-8990",
    Group = "Tests")]
public sealed class PromiseToFireEventRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.Root(node) == "fireEvent" && Ts.Args(node).FirstOrDefault() is { Kind: "call_expression" } target && Calls.CalleeName(target) is { } name && (name.StartsWith("findBy", StringComparison.Ordinal) || name.StartsWith("findAllBy", StringComparison.Ordinal)) ? At(target, "This is a promise, not an element. Await it.") : null;
}
