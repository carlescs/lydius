using System.Text.RegularExpressions;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>"\128"</c> is the character <c>\12</c> and then an 8.
/// </summary>
[LydiusRule(
    "java/octal-escape-before-digit",
    FindingKind.Sast,
    "Octal escape followed by a digit",
    Severity.Low,
    "\"\\128\" is the character \\12 and then an 8.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9359",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed partial class OctalEscapeBeforeDigitRule() : JavaNodeRule("string_literal", "character_literal")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Octal().IsMatch(node.Text) ? At(node, "The digit after it is not part of the escape. Write \\u….") : null;

    [GeneratedRegex(@"(?<!\\)(?:\\\\)*\\(?:[0-3][0-7]{2}|[4-7][0-7]|[0-7]{1,2}(?=[89]))[0-9]", RegexOptions.CultureInvariant)]
    private static partial Regex Octal();
}
