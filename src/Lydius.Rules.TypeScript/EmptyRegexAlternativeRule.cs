using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>(a||b)</c> and <c>(a|)</c>: one <c>|</c> too many matches anything.
/// </summary>
[LydiusRule(
    "typescript/empty-regex-alternative",
    FindingKind.Sast,
    "Empty alternative in a regular expression",
    Severity.Medium,
    "(a||b) and (a|): one | too many matches anything.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6323",
    Group = "Regular expressions")]
public sealed class EmptyRegexAlternativeRule() : TypeScriptNodeRule("regex", "new_expression", "call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Regexes.Problem(node, RegexIssue.EmptyAlternative) is not null ? At(node, "The empty alternative always matches. Remove a |, or write ? after the group.") : null;
}
