using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Constant patterns of <c>new RegExp('…')</c> with a syntax error: the call throws.
/// </summary>
[LydiusRule(
    "typescript/invalid-regex",
    FindingKind.Sast,
    "Regular expression that does not compile",
    Severity.High,
    "Constant patterns of new RegExp('…') with a syntax error: the call throws.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5856",
    Group = "Regular expressions")]
public sealed class InvalidRegexRule() : TypeScriptNodeRule("new_expression", "call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Regexes.Problem(node, RegexIssue.Invalid) is { } problem ? At(node, $"This throws: {problem.Text}") : null;
}
