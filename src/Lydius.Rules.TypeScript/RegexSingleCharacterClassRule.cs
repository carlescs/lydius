using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>[a]</c>, which is <c>a</c>.
/// </summary>
[LydiusRule(
    "typescript/regex-single-character-class",
    FindingKind.Sast,
    "Class of one character",
    Severity.Info,
    "[a], which is a.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6397",
    Group = "Regular expressions",
    IsCodeSmell = true)]
public sealed class RegexSingleCharacterClassRule() : TypeScriptNodeRule("regex", "new_expression", "call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Regexes.Problem(node, RegexIssue.SingleCharacterClass) is { } problem ? At(node, $"Write {problem.Text} without the brackets.") : null;
}
