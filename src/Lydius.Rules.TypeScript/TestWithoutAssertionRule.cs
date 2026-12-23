using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Tests that call nothing named like an assertion (<c>expect</c>, <c>assert</c>, <c>verify</c>, <c>should</c>…).
/// </summary>
[LydiusRule(
    "typescript/test-without-assertion",
    FindingKind.Sast,
    "Test without an assertion",
    Severity.Low,
    "Tests that call nothing named like an assertion (expect, assert, verify, should…).",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2699",
    Group = "Tests",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class TestWithoutAssertionRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Ts.IsTest(node) && Ts.Callback(node) is { } body && !body.Descendants().Any(d => d.Kind == "call_expression" && Ts.Root(d) is { } root && Names.Any(n => root.Contains(n, StringComparison.OrdinalIgnoreCase)) || d.Kind == "property_identifier" && (d.Text is "should" || d.Text.StartsWith("expect", StringComparison.Ordinal) || d.Text.StartsWith("assert", StringComparison.Ordinal)))
            ? At(node.Field("function")!, "This only fails when something throws. Check the result.")
            : null;

    private static readonly string[] Names = ["expect", "assert", "verify", "should", "fail", "check"];
}
