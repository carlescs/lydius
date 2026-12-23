using System.Text.RegularExpressions;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>$a</c> and <c>a^</c>: nothing comes after the end or before the start (without <c>MULTILINE</c>).
/// </summary>
[LydiusRule(
    "java/regex-boundary-never-matches",
    FindingKind.Sast,
    "Anchor in a place where it never matches",
    Severity.High,
    "$a and a^: nothing comes after the end or before the start (without MULTILINE).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5996",
    Group = "Regular expressions")]
public sealed partial class RegexBoundaryNeverMatchesRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Regexes.Pattern(node) is { } pattern && !Regexes.Flags(node).Contains("MULTILINE", StringComparison.Ordinal) && !pattern.Contains("(?", StringComparison.Ordinal) && !pattern.Contains('[', StringComparison.Ordinal) && Regex().Match(pattern) is { Success: true } match ? At(node, $"{match.Value} never matches: the anchor is in the middle. Escape it, or move it.") : null;

    [GeneratedRegex(@"(?<![\\\[^])\$[A-Za-z0-9]|(?<![\\\[^])[A-Za-z0-9]\^(?![\]])", RegexOptions.CultureInvariant)]
    private static partial Regex Regex();
}
