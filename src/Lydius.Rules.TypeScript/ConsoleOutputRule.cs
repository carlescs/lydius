using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>console.log</c>, <c>info</c>, <c>debug</c> and <c>dir</c> calls.
/// </summary>
[LydiusRule(
    "typescript/console-output",
    FindingKind.Sast,
    "Output on the console",
    Severity.Low,
    "console.log, info, debug and dir calls.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-106",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ConsoleOutputRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        node.Field("function") is { Kind: "member_expression" } callee && callee.Field("object")?.Text == "console" && callee.Field("property")?.Text is "log" or "info" or "debug" or "dir" or "table" ? At(node, "Use a logger, or remove it.") : null;
}
