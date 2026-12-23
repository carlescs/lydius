using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>toThrow()</c> without the error or message expected.
/// </summary>
[LydiusRule(
    "typescript/any-error-expected",
    FindingKind.Sast,
    "Test that accepts any error",
    Severity.Info,
    "toThrow() without the error or message expected.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5958",
    Group = "Tests",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class AnyErrorExpectedRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) is "toThrow" or "toThrowError" && Ts.Args(node).Count == 0 && Ts.Expectation(node) is not null && node.Field("function")?.Field("object") is not { Kind: "member_expression" } ? At(node, "Another error would pass as well. Name the type or message.") : null;
}
