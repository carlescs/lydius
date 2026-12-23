using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>()</c> matches nothing: a parenthesis was not escaped.
/// </summary>
[LydiusRule(
    "java/empty-regex-group",
    FindingKind.Sast,
    "Empty group in a regular expression",
    Severity.Low,
    "() matches nothing: a parenthesis was not escaped.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6331",
    Group = "Regular expressions",
    IsCodeSmell = true)]
public sealed class EmptyRegexGroupRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Regexes.Problem(node, RegexIssue.EmptyGroup) is not null ? At(node, "The group is empty. Fill it, or escape the parentheses.") : null;
}
