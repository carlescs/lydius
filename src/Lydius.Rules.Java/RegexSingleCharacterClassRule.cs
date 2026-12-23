using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>[a]</c>, which is <c>a</c>.
/// </summary>
[LydiusRule(
    "java/regex-single-character-class",
    FindingKind.Sast,
    "Class of one character",
    Severity.Info,
    "[a], which is a.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6397",
    Group = "Regular expressions",
    IsCodeSmell = true)]
public sealed class RegexSingleCharacterClassRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Regexes.Problem(node, RegexIssue.SingleCharacterClass) is { } problem ? At(node, $"Write {problem.Text} without the brackets.") : null;
}
