using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>equals(Object)</c> methods that cast their argument without testing its type: they throw for other objects and
/// for <c>null</c>.
/// </summary>
[LydiusRule(
    "java/unchecked-equals-cast",
    FindingKind.Sast,
    "equals that casts without a check",
    Severity.Medium,
    "equals(Object) methods that cast their argument without testing its type: they throw for other objects and for null.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2097",
    Group = "Reliability")]
public sealed class UncheckedEqualsCastRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name")?.Text == "equals" && J.Parameters(node) is [{ } parameter] && J.Simple(parameter.Field("type")) == "Object" && node.Field("body") is { } body && J.Own(body).FirstOrDefault(c => c.Kind == "cast_expression" && c.Field("value")?.Text == J.ParameterName(parameter)) is { } cast && !J.Own(body).Any(n => n.Kind == "instanceof_expression" || J.Name(n) is "getClass" or "isInstance" or "isAssignableFrom" or "canEqual" || n.Kind == "catch_clause")
            ? At(cast, "For another type, or null, this throws instead of answering false. Use instanceof first.") : null;
}
