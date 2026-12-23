using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Analysis;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Emoji with a skin tone, flags and letters with a combining accent in <c>[…]</c>: the class matches each part on
/// its own.
/// </summary>
[LydiusRule(
    "java/combined-character-in-class",
    FindingKind.Sast,
    "Character of several parts in a class",
    Severity.Medium,
    "Emoji with a skin tone, flags and letters with a combining accent in […]: the class matches each part on its own.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5868",
    Group = "Regular expressions")]
public sealed class CombinedCharacterInClassRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Regexes.Problem(node, RegexIssue.CombinedCharacterInClass) is not null ? At(node, "The class matches each part of this character on its own. Use alternatives: (?:…|…).") : null;
}
