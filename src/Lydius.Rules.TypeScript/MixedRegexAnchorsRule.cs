using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>^a|b|c$</c> matches texts that start with <c>a</c>, contain <c>b</c> or end with <c>c</c>; <c>^(?:a|b|c)$</c>
/// was probably meant.
/// </summary>
[LydiusRule(
    "typescript/mixed-regex-anchors",
    FindingKind.Sast,
    "Anchor that belongs to one alternative only",
    Severity.Medium,
    "^a|b|c$ matches texts that start with a, contain b or end with c; ^(?:a|b|c)$ was probably meant.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5850",
    Group = "Regular expressions")]
public sealed class MixedRegexAnchorsRule() : TypeScriptNodeRule("regex", "new_expression", "call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Regexes.Problem(node, RegexIssue.MixedAnchors) is not null ? At(node, "Each anchor belongs to its own alternative only. Put the alternatives in a group.") : null;
}
