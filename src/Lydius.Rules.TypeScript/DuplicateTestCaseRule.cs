using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>it.each</c> with the same data twice.
/// </summary>
[LydiusRule(
    "typescript/duplicate-test-case",
    FindingKind.Sast,
    "Same row twice in a parameterized test",
    Severity.Low,
    "it.each with the same data twice.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-9078",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class DuplicateTestCaseRule() : TypeScriptNodeRule("array")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Parent is { Kind: "arguments", Parent: { } call } && Calls.CalleeName(call) == "each" && Ts.Root(call) is "it" or "test" or "describe" && node.NamedChildren.Where(c => c.Kind != "comment").GroupBy(c => c.Text, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1) is { } repeated && Ts.IsPure(repeated.First()) ? At(repeated.Last(), "An earlier row has the same data. Remove it, or fix the copy.") : null;
}
