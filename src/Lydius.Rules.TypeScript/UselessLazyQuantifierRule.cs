using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>/a+?/</c> at the end of a regex: it always stops as early as it can.
/// </summary>
[LydiusRule(
    "typescript/useless-lazy-quantifier",
    FindingKind.Sast,
    "Lazy quantifier with nothing after it",
    Severity.Low,
    "/a+?/ at the end of a regex: it always stops as early as it can.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6019",
    Group = "Regular expressions",
    IsCodeSmell = true)]
public sealed class UselessLazyQuantifierRule() : TypeScriptNodeRule("regex", "new_expression", "call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Regexes.Problem(node, RegexIssue.UselessLazyQuantifier) is { } problem ? At(node, $"Nothing follows {problem.Text}, so it always matches as little as it can. Remove the ?, or add what comes next.") : null;
}
