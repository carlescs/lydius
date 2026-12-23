using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>(int) System.currentTimeMillis()</c>, and <c>x * 1000</c> of an <c>int</c> given to <c>new Date(…)</c>: both
/// overflow.
/// </summary>
[LydiusRule(
    "java/seconds-as-timestamp",
    FindingKind.Sast,
    "Timestamp cut to an int",
    Severity.Medium,
    "(int) System.currentTimeMillis(), and x * 1000 of an int given to new Date(…): both overflow.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9346",
    Group = "Reliability")]
public sealed class SecondsAsTimestampRule() : JavaNodeRule("cast_expression", "object_creation_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "cast_expression")
        {
            return node.Field("type")?.Text == "int" && node.Field("value") is { } value && (J.IsStaticCall(value, "java.lang.System", "currentTimeMillis") || J.Name(value) == "getTime") ? At(node, "The number does not fit in an int. Keep it as long.") : null;
        }

        return J.IsNew(node, "java.util.Date", "java.sql.Timestamp") && J.Args(node) is [{ } time] && J.Inner(time) is { Kind: "binary_expression" } product && J.Op(product) == "*" && J.Primitive(product) == "int" ? At(time, "This overflows as an int. Write 1000L.") : null;
    }
}
