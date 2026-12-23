using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>[0-9]</c>, <c>[A-Za-z0-9_]</c>, <c>{0,1}</c>, <c>{1,}</c> and <c>{0,}</c>, which are <c>\d</c>, <c>\w</c>,
/// <c>?</c>, <c>+</c> and <c>*</c>.
/// </summary>
[LydiusRule(
    "typescript/verbose-regex",
    FindingKind.Sast,
    "Regular expression with a shorter form",
    Severity.Info,
    "[0-9], [A-Za-z0-9_], {0,1}, {1,} and {0,}, which are \\d, \\w, ?, + and *.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6353",
    Group = "Regular expressions",
    IsCodeSmell = true)]
public sealed class VerboseRegexRule() : TypeScriptNodeRule("regex", "new_expression", "call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Regexes.Problem(node, RegexIssue.VerboseSyntax) is { } problem ? At(node, $"{problem.Text} has a shorter form.") : null;
}
