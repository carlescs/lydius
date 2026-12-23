using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>==</c> and <c>!=</c> between two <c>String</c> or two boxed values: it compares references.
/// </summary>
[LydiusRule(
    "java/reference-equality",
    FindingKind.Sast,
    "Text or boxed numbers compared with ==",
    Severity.High,
    "== and != between two String or two boxed values: it compares references.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4973",
    Group = "Reliability")]
public sealed class ReferenceEqualityRule() : JavaNodeRule("binary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Op(node) is ("==" or "!=") and var op && node.Field("left") is { } left && node.Field("right") is { } right && !J.IsNull(left) && !J.IsNull(right) && (IsText(left) && IsText(right) || J.IsBoxed(left) && J.IsBoxed(right) && !J.Is(left, "java.lang.Boolean")) && !(J.Method(node) is { } method && (method.Field("name")?.Text == "equals" || method.Descendants("method_invocation").Any(c => J.Name(c) is "equals" or "equalsIgnoreCase" or "compareTo" && (J.Same(J.Receiver(c), left) || J.Same(J.Arg(c, 0), left))))))
        {
            return At(node, $"This compares references, not values. Use {(op == "!=" ? "!" : string.Empty)}equals.");
        }

        return null;
    }

    private static bool IsText(JavaNode node) => J.IsString(node) && J.VariableOf(node) is not { Value: { Kind: "object_creation_expression" } };
}
