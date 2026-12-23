using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>static</c> fields of types that are not safe for several threads: <c>SimpleDateFormat</c>, <c>Calendar</c>,
/// <c>Matcher</c>, <c>DocumentBuilder</c>…
/// </summary>
[LydiusRule(
    "java/shared-formatter",
    FindingKind.Sast,
    "SimpleDateFormat or Calendar shared by threads",
    Severity.High,
    "static fields of types that are not safe for several threads: SimpleDateFormat, Calendar, Matcher, DocumentBuilder…",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2885",
    Group = "Reliability")]
public sealed class SharedFormatterRule() : JavaNodeRule("field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Has(node, "static") && node.Tree.IsAnyType(node.Field("type"), "java.text.SimpleDateFormat", "java.text.DateFormat", "java.util.Calendar", "java.util.GregorianCalendar", "java.util.regex.Matcher", "java.text.DecimalFormat", "java.text.NumberFormat", "java.text.MessageFormat", "javax.xml.xpath.XPath", "javax.xml.parsers.DocumentBuilder"))
        {
            return At(node, $"Two threads that use this at once get wrong results. Use {(J.Simple(node.Field("type")) is "SimpleDateFormat" or "DateFormat" ? "DateTimeFormatter" : "a local variable or ThreadLocal")}.");
        }

        return null;
    }
}
