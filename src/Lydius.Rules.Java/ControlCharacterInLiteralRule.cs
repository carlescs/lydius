using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Tabs, zero-width spaces and other characters in a literal that nobody can see.
/// </summary>
[LydiusRule(
    "java/control-character-in-literal",
    FindingKind.Sast,
    "Invisible character in a text",
    Severity.Low,
    "Tabs, zero-width spaces and other characters in a literal that nobody can see.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2479",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ControlCharacterInLiteralRule() : JavaNodeRule("string_literal", "character_literal")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Text.FirstOrDefault(c => c is < ' ' and not ('\n' or '\r') or '\u00a0' or '\u200b' or '\u200c' or '\u200d' or '\u2028' or '\u2029' or '\u2060' or '\ufeff') is var hidden && hidden != default && !node.Text.StartsWith("\"\"\"", StringComparison.Ordinal) ? At(node, $"Nobody can see the character U+{(int)hidden:X4} in it. Write \\u{(int)hidden:x4}.") : null;
}
