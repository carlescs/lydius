using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>()</c> matches nothing: a parenthesis was not escaped.
/// </summary>
[LydiusRule(
    "typescript/empty-regex-group",
    FindingKind.Sast,
    "Empty group in a regular expression",
    Severity.Low,
    "() matches nothing: a parenthesis was not escaped.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6331",
    Group = "Regular expressions",
    IsCodeSmell = true)]
public sealed class EmptyRegexGroupRule() : TypeScriptNodeRule("regex", "new_expression", "call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Regexes.Problem(node, RegexIssue.EmptyGroup) is not null ? At(node, "The group is empty. Fill it, or escape the parentheses.") : null;
}
