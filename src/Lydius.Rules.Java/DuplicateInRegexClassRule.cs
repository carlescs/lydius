using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Classes that name a character twice, or one that a range or <c>\w</c>, <c>\d</c>, <c>\s</c> of the class already
/// covers.
/// </summary>
[LydiusRule(
    "java/duplicate-in-regex-class",
    FindingKind.Sast,
    "Character twice in a class",
    Severity.Low,
    "Classes that name a character twice, or one that a range or \\w, \\d, \\s of the class already covers.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5869",
    Group = "Regular expressions",
    IsCodeSmell = true)]
public sealed class DuplicateInRegexClassRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Regexes.Problem(node, RegexIssue.DuplicateInClass) is { } problem ? At(node, $"The class already matches {problem.Text}. Remove it; a range or a dash may be wrong.") : null;
}
