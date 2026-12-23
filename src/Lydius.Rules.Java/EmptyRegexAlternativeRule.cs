using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>(a||b)</c> and <c>(a|)</c>: one <c>|</c> too many matches anything.
/// </summary>
[LydiusRule(
    "java/empty-regex-alternative",
    FindingKind.Sast,
    "Empty alternative in a regular expression",
    Severity.Medium,
    "(a||b) and (a|): one | too many matches anything.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6323",
    Group = "Regular expressions")]
public sealed class EmptyRegexAlternativeRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Regexes.Problem(node, RegexIssue.EmptyAlternative) is not null ? At(node, "The empty alternative always matches. Remove a |, or write ? after the group.") : null;
}
