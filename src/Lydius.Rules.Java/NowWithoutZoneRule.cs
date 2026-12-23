using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>LocalDate.now()</c> takes the zone of the computer; <c>now(zone)</c> or <c>now(clock)</c> says which, and can
/// be tested.
/// </summary>
[LydiusRule(
    "java/now-without-zone",
    FindingKind.Sast,
    "Time of now without a zone",
    Severity.Info,
    "LocalDate.now() takes the zone of the computer; now(zone) or now(clock) says which, and can be tested.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-8688",
    Group = "Dates",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class NowWithoutZoneRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Args(node).Count == 0 && J.IsStaticCall(node, "java.time." + (J.Receiver(node)?.Text ?? "LocalDate"), "now") && J.Receiver(node)?.Text is "LocalDate" or "LocalDateTime" or "LocalTime" or "ZonedDateTime" or "OffsetDateTime" or "Year" or "YearMonth" ? At(node, "It takes the zone of the computer. Pass a ZoneId or a Clock.") : null;
}
