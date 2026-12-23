using System.Text.RegularExpressions;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// <c>\p{…}</c> and <c>\u{…}</c> without the <c>u</c> or <c>v</c> flag: <c>\p</c> is then the letter p.
/// </summary>
[LydiusRule(
    "typescript/unicode-regex-without-flag",
    FindingKind.Sast,
    "Unicode class without the u flag",
    Severity.Medium,
    "\\p{…} and \\u{…} without the u or v flag: \\p is then the letter p.",
    HelpUri = "https://rules.sonarsource.com/javascript/RSPEC-5867",
    Group = "Regular expressions")]
public sealed class UnicodeRegexWithoutFlagRule() : TypeScriptNodeRule("regex", "new_expression", "call_expression")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Regexes.Pattern(node) is { } pattern && !Regexes.Flags(node).Contains('u', StringComparison.Ordinal) && !Regexes.Flags(node).Contains('v', StringComparison.Ordinal) && Property.IsMatch(pattern) ? At(node, "Without the u flag, \\p is the letter p. Add the flag.") : null;

    private static readonly Regex Property = new(@"(?<!\\)(?:\\\\)*\\(?:[pP]\{[A-Za-z_=]+\}|u\{[0-9A-Fa-f]+\})", RegexOptions.CultureInvariant | RegexOptions.Compiled, TimeSpan.FromSeconds(1));
}
