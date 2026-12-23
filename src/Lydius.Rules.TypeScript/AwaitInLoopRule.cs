using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>await</c> in the body of a <c>for</c> loop: each round waits for the one before.
/// </summary>
[LydiusRule(
    "typescript/await-in-loop",
    FindingKind.Sast,
    "await in a loop",
    Severity.Info,
    "await in the body of a for loop: each round waits for the one before.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-9382",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class AwaitInLoopRule() : TypeScriptNodeRule("await_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Ancestors().TakeWhile(a => !Calls.IsFunction(a)).FirstOrDefault(a => a.Kind is "for_statement" or "for_in_statement") is { } loop && loop.Field("body") is { } body && node.StartIndex >= body.StartIndex && !loop.Children.Any(c => c.Kind == "await") && !Ts.Own(body).Any(n => n.Kind is "break_statement" or "return_statement")
            ? At(node, "Each round waits for the one before. Start them together and await Promise.all, if order does not matter.")
            : null;
}
