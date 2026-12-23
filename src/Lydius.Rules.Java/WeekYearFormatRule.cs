using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>YYYY</c> is the year of the week, which differs from <c>yyyy</c> around New Year (formats with <c>ww</c> are
/// left out).
/// </summary>
[LydiusRule(
    "java/week-year-format",
    FindingKind.Sast,
    "YYYY in a date format",
    Severity.High,
    "YYYY is the year of the week, which differs from yyyy around New Year (formats with ww are left out).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3986",
    Group = "Reliability")]
public sealed class WeekYearFormatRule() : JavaNodeRule("object_creation_expression", "method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        (J.IsNew(node, "java.text.SimpleDateFormat") || J.IsStaticCall(node, "java.time.format.DateTimeFormatter", "ofPattern")) && J.Arg(node, 0) is { } pattern && J.Text(pattern) is { } text && (text.Contains("YY", StringComparison.Ordinal) && !text.Contains('w', StringComparison.Ordinal) || text.Contains("yy", StringComparison.Ordinal) && text.Contains("ww", StringComparison.Ordinal) && !text.Contains('M', StringComparison.Ordinal))
            ? At(pattern, "Y is the year that a week belongs to. Around New Year it differs from y; use y with months and days, Y with weeks.") : null;
}
