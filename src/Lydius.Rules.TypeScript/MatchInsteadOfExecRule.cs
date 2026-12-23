using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>text.match(/…/)</c> without the <c>g</c> flag: <c>exec</c> does it a little faster.
/// </summary>
[LydiusRule(
    "typescript/match-instead-of-exec",
    FindingKind.Sast,
    "match for one match",
    Severity.Info,
    "text.match(/…/) without the g flag: exec does it a little faster.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6594",
    Group = "Performance",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class MatchInsteadOfExecRule() : TypeScriptNodeRule("call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Calls.CalleeName(node) == "match" && Ts.Args(node) is [{ Kind: "regex" } regex] && regex.Field("flags")?.Text.Contains('g', StringComparison.Ordinal) != true ? At(node, "Write /…/.exec(text).") : null;
}
