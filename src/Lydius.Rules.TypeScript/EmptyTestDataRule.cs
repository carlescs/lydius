using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>it.each([])</c>: no test runs.
/// </summary>
[LydiusRule(
    "typescript/empty-test-data",
    FindingKind.Sast,
    "Parameterized test without data",
    Severity.Medium,
    "it.each([]): no test runs.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-8998",
    Group = "Tests")]
public sealed class EmptyTestDataRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) == "each" && Ts.Root(node) is "it" or "test" or "describe" && Ts.Args(node) is [{ Kind: "array" } data] && !data.NamedChildren.Any(c => c.Kind != "comment") ? At(node, "No test runs without data. Add a row, or remove the test.") : null;
}
