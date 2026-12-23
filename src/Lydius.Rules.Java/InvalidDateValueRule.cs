using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>LocalDate.of(2024, 13, 1)</c>, <c>LocalTime.of(25, 0)</c>, <c>calendar.set(2024, 12, 1)</c> (months of
/// <c>Calendar</c> start at 0).
/// </summary>
[LydiusRule(
    "java/invalid-date-value",
    FindingKind.Sast,
    "Month, day or hour that does not exist",
    Severity.Medium,
    "LocalDate.of(2024, 13, 1), LocalTime.of(25, 0), calendar.set(2024, 12, 1) (months of Calendar start at 0).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2110",
    Group = "Reliability")]
public sealed class InvalidDateValueRule() : JavaNodeRule("method_invocation", "object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        var args = J.Args(node).Select(J.Integer).ToList();
        if (J.IsStaticCall(node, "java.time.LocalDate", "of") || J.IsStaticCall(node, "java.time.LocalDateTime", "of"))
        {
            return CheckDate(node, args);
        }

        if (J.IsStaticCall(node, "java.time.LocalTime", "of"))
        {
            return CheckTime(node, args);
        }

        var isCalendar = J.IsNew(node, "java.util.GregorianCalendar") || J.Name(node) == "set" && J.Is(J.Receiver(node), "java.util.Calendar", "java.util.GregorianCalendar");
        return isCalendar && args.Count > 2 && (IsOutside(args[1], 0, 11) || IsOutside(args[2], 1, 31)) ? At(node, "Months go from 0 to 11 here, and days from 1 to 31. Use Calendar.JANUARY… or LocalDate.") : null;
    }

    private static bool IsOutside(long? value, int minimum, int maximum) => value < minimum || value > maximum;

    private static JavaRuleMatch? CheckDate(JavaNode node, List<long?> args)
    {
        if (args.Count > 1 && IsOutside(args[1], 1, 12))
        {
            return At(node, $"There is no month {args[1]}.");
        }

        return args.Count > 2 && IsOutside(args[2], 1, 31) ? At(node, $"There is no day {args[2]}.") : null;
    }

    private static JavaRuleMatch? CheckTime(JavaNode node, List<long?> args)
    {
        if (args.Count > 0 && IsOutside(args[0], 0, 23))
        {
            return At(node, $"There is no hour {args[0]}.");
        }

        return args.Skip(1).Take(2).Any(a => IsOutside(a, 0, 59)) ? At(node, "Minutes and seconds go from 0 to 59.") : null;
    }
}
