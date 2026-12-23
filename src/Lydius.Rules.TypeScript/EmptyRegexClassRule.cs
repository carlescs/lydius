using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>[]</c> matches nothing, so the regex never does.
/// </summary>
[LydiusRule(
    "typescript/empty-regex-class",
    FindingKind.Sast,
    "Empty class in a regular expression",
    Severity.Medium,
    "[] matches nothing, so the regex never does.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-2639",
    Group = "Regular expressions")]
public sealed class EmptyRegexClassRule() : TypeScriptNodeRule("regex", "new_expression", "call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Regexes.Problem(node, RegexIssue.EmptyClass) is not null ? At(node, "[] matches no character, so this never matches. Fill it, or escape the bracket.") : null;
}
