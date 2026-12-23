using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Emoji with a skin tone, flags and letters with a combining accent in <c>[…]</c>: the class matches each part on
/// its own.
/// </summary>
[LydiusRule(
    "typescript/combined-character-in-class",
    FindingKind.Sast,
    "Character of several parts in a class",
    Severity.Medium,
    "Emoji with a skin tone, flags and letters with a combining accent in […]: the class matches each part on its own.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5868",
    Group = "Regular expressions")]
public sealed class CombinedCharacterInClassRule() : TypeScriptNodeRule("regex", "new_expression", "call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Regexes.Problem(node, RegexIssue.CombinedCharacterInClass) is not null ? At(node, "The class matches each part of this character on its own. Use alternatives: (?:…|…).") : null;
}
