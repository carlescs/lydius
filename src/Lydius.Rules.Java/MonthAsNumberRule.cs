using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>LocalDate.of(2026, 3, 4)</c>: is it March or April? <c>Month.MARCH</c> says it.
/// </summary>
[LydiusRule(
    "java/month-as-number",
    FindingKind.Sast,
    "Month written as a number",
    Severity.Info,
    "LocalDate.of(2026, 3, 4): is it March or April? Month.MARCH says it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-8694",
    Group = "Dates",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class MonthAsNumberRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Name(node) == "of" && J.Receiver(node)?.Text is ("LocalDate" or "LocalDateTime" or "YearMonth" or "MonthDay") and var type && J.Arg(node, type == "MonthDay" ? 0 : 1) is { Kind: "decimal_integer_literal" } month)
        {
            return At(month, "Write the month by its name: Month.MARCH.");
        }

        return null;
    }
}
