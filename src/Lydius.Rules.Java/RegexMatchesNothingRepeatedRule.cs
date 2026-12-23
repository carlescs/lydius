using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>(a*)*</c> and <c>(a|b?)+</c>: the repeated part can match the empty text.
/// </summary>
[LydiusRule(
    "java/regex-matches-nothing-repeated",
    FindingKind.Sast,
    "Repeated group that can match nothing",
    Severity.Medium,
    "(a*)* and (a|b?)+: the repeated part can match the empty text.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5842",
    Group = "Regular expressions")]
public sealed class RegexMatchesNothingRepeatedRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Regexes.Problem(node, RegexIssue.RepeatsNothing) is { } problem ? At(node, $"{problem.Text} repeats something that can be empty. Make a part of it required.") : null;
}
