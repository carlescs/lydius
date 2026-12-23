using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>[0-9]</c>, <c>[A-Za-z0-9_]</c>, <c>{0,1}</c>, <c>{1,}</c> and <c>{0,}</c>, which are <c>\d</c>, <c>\w</c>,
/// <c>?</c>, <c>+</c> and <c>*</c>.
/// </summary>
[LydiusRule(
    "java/verbose-regex",
    FindingKind.Sast,
    "Regular expression with a shorter form",
    Severity.Info,
    "[0-9], [A-Za-z0-9_], {0,1}, {1,} and {0,}, which are \\d, \\w, ?, + and *.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6353",
    Group = "Regular expressions",
    IsCodeSmell = true)]
public sealed class VerboseRegexRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Regexes.Problem(node, RegexIssue.VerboseSyntax) is { } problem ? At(node, $"{problem.Text} has a shorter form.") : null;
}
