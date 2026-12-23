using System.Text.RegularExpressions;
using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Constant ids that are no zone (<c>"CET+1"</c>, <c>"Madrid"</c>): Java then uses GMT without a word.
/// </summary>
[LydiusRule(
    "java/time-zone-by-text",
    FindingKind.Sast,
    "TimeZone.getTimeZone with an unknown id",
    Severity.Low,
    "Constant ids that are no zone (\"CET+1\", \"Madrid\"): Java then uses GMT without a word.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9363",
    Group = "Reliability")]
public sealed class TimeZoneByTextRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsStaticCall(node, "java.util.TimeZone", "getTimeZone") && J.Args(node) is [{ } id] && J.Text(id) is { } text && !text.Contains('/', StringComparison.Ordinal) && !Regex.IsMatch(text, @"^(?:[A-Z]{3,4}(?:\d[A-Z]{3})?|GMT[+-]\d{1,2}(?::?\d{2})?|Zulu|Universal|Greenwich|Cuba|Egypt|Eire|Hongkong|Iceland|Iran|Israel|Jamaica|Japan|Kwajalein|Libya|Navajo|Poland|Portugal|Singapore|Turkey|UCT|GB)$", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1)) ? At(id, "Java does not know this zone and uses GMT without a word. Use ZoneId.of, which throws.") : null;
}
