using System.Text.RegularExpressions;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>\u00e9</c> in a text, for letters that readers can see.
/// </summary>
[LydiusRule(
    "java/unicode-escape",
    FindingKind.Sast,
    "Escape for a letter that can be written",
    Severity.Info,
    "\\u00e9 in a text, for letters that readers can see.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2973",
    Group = "Style",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class UnicodeEscapeRule() : JavaNodeRule("string_literal")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Regex.Match(node.Text, @"(?<!\\)(?:\\\\)*\\u+([0-9a-fA-F]{4})", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)) is { Success: true } match && char.IsLetterOrDigit((char)Convert.ToInt32(match.Groups[1].Value, 16)) && Convert.ToInt32(match.Groups[1].Value, 16) < 0x250 ? At(node, $"Write {(char)Convert.ToInt32(match.Groups[1].Value, 16)} itself.") : null;
}
