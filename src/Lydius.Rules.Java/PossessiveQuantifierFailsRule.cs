using System.Text.RegularExpressions;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>.*+x</c> and <c>\d++\d</c>: the first part takes all, so the rest never matches.
/// </summary>
[LydiusRule(
    "java/possessive-quantifier-fails",
    FindingKind.Sast,
    "Possessive quantifier that leaves nothing",
    Severity.High,
    ".*+x and \\d++\\d: the first part takes all, so the rest never matches.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5994",
    Group = "Regular expressions")]
public sealed partial class PossessiveQuantifierFailsRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        Regexes.Pattern(node) is { } pattern && Regex().Match(pattern) is { Success: true } match ? At(node, $"{match.Value} never matches: the first part keeps everything. Remove the second +.") : null;

    [GeneratedRegex(@"(?<!\\)\.[*+]\+[A-Za-z0-9]|(\\[dws])[*+]\+\1", RegexOptions.CultureInvariant)]
    private static partial Regex Regex();
}
