using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>/a+?/</c> at the end of a regex: it always stops as early as it can.
/// </summary>
[LydiusRule(
    "java/useless-lazy-quantifier",
    FindingKind.Sast,
    "Lazy quantifier with nothing after it",
    Severity.Low,
    "/a+?/ at the end of a regex: it always stops as early as it can.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6019",
    Group = "Regular expressions",
    IsCodeSmell = true)]
public sealed class UselessLazyQuantifierRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Regexes.Problem(node, RegexIssue.UselessLazyQuantifier) is { } problem ? At(node, $"Nothing follows {problem.Text}, so it always matches as little as it can. Remove the ?, or add what comes next.") : null;
}
