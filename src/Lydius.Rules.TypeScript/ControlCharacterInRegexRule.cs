using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>\x00</c> to <c>\x1f</c> in a regex, usually a mistyped escape.
/// </summary>
[LydiusRule(
    "typescript/control-character-in-regex",
    FindingKind.Sast,
    "Control character in a regular expression",
    Severity.Low,
    "\\x00 to \\x1f in a regex, usually a mistyped escape.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-6324",
    Group = "Regular expressions")]
public sealed class ControlCharacterInRegexRule() : TypeScriptNodeRule("regex", "new_expression", "call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Regexes.Problem(node, RegexIssue.ControlCharacter) is { } problem ? At(node, $"{problem.Text} is a control character. Check the escape.") : null;
}
