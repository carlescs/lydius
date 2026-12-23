using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>a|b|c</c>, which <c>[abc]</c> does faster.
/// </summary>
[LydiusRule(
    "typescript/regex-single-character-alternatives",
    FindingKind.Sast,
    "Alternatives of one character",
    Severity.Info,
    "a|b|c, which [abc] does faster.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6035",
    Group = "Regular expressions",
    IsCodeSmell = true)]
public sealed class RegexSingleCharacterAlternativesRule() : TypeScriptNodeRule("regex", "new_expression", "call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Regexes.Problem(node, RegexIssue.SingleCharacterAlternatives) is { } problem ? At(node, $"Write {problem.Text} as a class: […].") : null;
}
