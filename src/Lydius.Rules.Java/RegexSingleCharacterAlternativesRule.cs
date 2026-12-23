using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>a|b|c</c>, which <c>[abc]</c> does faster.
/// </summary>
[LydiusRule(
    "java/regex-single-character-alternatives",
    FindingKind.Sast,
    "Alternatives of one character",
    Severity.Info,
    "a|b|c, which [abc] does faster.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6035",
    Group = "Regular expressions",
    IsCodeSmell = true)]
public sealed class RegexSingleCharacterAlternativesRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Regexes.Problem(node, RegexIssue.SingleCharacterAlternatives) is { } problem ? At(node, $"Write {problem.Text} as a class: […].") : null;
}
