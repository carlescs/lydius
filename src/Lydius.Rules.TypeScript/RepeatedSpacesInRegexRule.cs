using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Two or more spaces in a row: readers cannot count them.
/// </summary>
[LydiusRule(
    "typescript/repeated-spaces-in-regex",
    FindingKind.Sast,
    "Several spaces in a regular expression",
    Severity.Info,
    "Two or more spaces in a row: readers cannot count them.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6326",
    Group = "Regular expressions",
    IsCodeSmell = true)]
public sealed class RepeatedSpacesInRegexRule() : TypeScriptNodeRule("regex", "new_expression", "call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Regexes.Problem(node, RegexIssue.RepeatedSpaces) is not null ? At(node, "Write how many there are: / {3}/.") : null;
}
