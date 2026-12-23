using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>new Date()</c>, <c>Calendar.getInstance()</c> and <c>new SimpleDateFormat(…)</c>, which <c>java.time</c>
/// replaces.
/// </summary>
[LydiusRule(
    "java/old-date-class",
    FindingKind.Sast,
    "Old date class",
    Severity.Info,
    "new Date(), Calendar.getInstance() and new SimpleDateFormat(…), which java.time replaces.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2143",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class OldDateClassRule() : JavaNodeRule("object_creation_expression", "method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsNew(node, "java.util.Date", "java.text.SimpleDateFormat", "java.util.GregorianCalendar") || J.IsStaticCall(node, "java.util.Calendar", "getInstance") ? At(node, "java.time is clearer and safe for several threads. Use Instant, LocalDate or DateTimeFormatter.") : null;
}
