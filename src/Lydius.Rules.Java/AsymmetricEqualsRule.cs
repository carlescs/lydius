using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>equals</c> that compares <c>getClass()</c> with a fixed class: an object of a subclass is not equal to itself.
/// </summary>
[LydiusRule(
    "java/asymmetric-equals",
    FindingKind.Sast,
    "equals that breaks for subclasses",
    Severity.Medium,
    "equals that compares getClass() with a fixed class: an object of a subclass is not equal to itself.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2162",
    Group = "Reliability")]
public sealed class AsymmetricEqualsRule() : JavaNodeRule("binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Op(node) is "==" or "!=" && (node.Field("left") is { } left && J.Name(left) == "getClass" && node.Field("right")?.Kind == "class_literal" || node.Field("right") is { } right && J.Name(right) == "getClass" && node.Field("left")?.Kind == "class_literal") && J.Method(node) is { } method && method.Field("name")?.Text == "equals" && J.Owner(method) is { } type && !J.Has(type, "final") ? At(node, "An object of a subclass is not equal to itself. Compare with getClass(), or use instanceof.") : null;
}
