using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Classes that name a character twice, or one that a range or <c>\w</c>, <c>\d</c>, <c>\s</c> of the class already
/// covers.
/// </summary>
[LydiusRule(
    "typescript/duplicate-in-regex-class",
    FindingKind.Sast,
    "Character twice in a class",
    Severity.Low,
    "Classes that name a character twice, or one that a range or \\w, \\d, \\s of the class already covers.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5869",
    Group = "Regular expressions",
    IsCodeSmell = true)]
public sealed class DuplicateInRegexClassRule() : TypeScriptNodeRule("regex", "new_expression", "call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Regexes.Problem(node, RegexIssue.DuplicateInClass) is { } problem ? At(node, $"The class already matches {problem.Text}. Remove it; a range or a dash may be wrong.") : null;
}
