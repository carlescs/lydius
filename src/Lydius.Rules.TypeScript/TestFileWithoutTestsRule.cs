using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>describe</c> blocks with statements but no tests, not even in a loop or function they call.
/// </summary>
[LydiusRule(
    "typescript/test-file-without-tests",
    FindingKind.Sast,
    "Suite without tests",
    Severity.Low,
    "describe blocks with statements but no tests, not even in a loop or function they call.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2187",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class TestFileWithoutTestsRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.IsSuite(node) && Ts.Callback(node) is { } body && !node.Ancestors().Any(a => a.Kind == "call_expression" && Ts.IsSuite(a)) && !body.Descendants("call_expression").Any(c => Ts.IsTest(c) || Ts.IsSuite(c) || Ts.Root(c) is "it" or "test" or "describe" or "specify" or "context" or "suite" || c.Field("function") is { Kind: "identifier" } called && !Ts.IsHook(c) && called.Text is not "expect")
            ? At(node.Field("function")!, "No test runs here. Add one, or remove the suite.")
            : null;
}
