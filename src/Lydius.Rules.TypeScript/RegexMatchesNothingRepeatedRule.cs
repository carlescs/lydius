using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>(a*)*</c> and <c>(a|b?)+</c>: the repeated part can match the empty text.
/// </summary>
[LydiusRule(
    "typescript/regex-matches-nothing-repeated",
    FindingKind.Sast,
    "Repeated group that can match nothing",
    Severity.Medium,
    "(a*)* and (a|b?)+: the repeated part can match the empty text.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5842",
    Group = "Regular expressions")]
public sealed class RegexMatchesNothingRepeatedRule() : TypeScriptNodeRule("regex", "new_expression", "call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Regexes.Problem(node, RegexIssue.RepeatsNothing) is { } problem ? At(node, $"{problem.Text} repeats something that can be empty. Make a part of it required.") : null;
}
