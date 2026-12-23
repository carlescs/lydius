using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>if (flag)</c> with a <c>Boolean</c> that can be <c>null</c> throws a <c>NullPointerException</c>.
/// </summary>
[LydiusRule(
    "java/boxed-boolean-condition",
    FindingKind.Sast,
    "Boolean object as a condition",
    Severity.Low,
    "if (flag) with a Boolean that can be null throws a NullPointerException.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5411",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class BoxedBooleanConditionRule() : JavaNodeRule("if_statement", "while_statement", "ternary_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Field("condition") is { } condition && J.Inner(condition) is var inner && (inner.Kind == "unary_expression" && J.Op(inner) == "!" ? inner.Field("operand") : inner) is { Kind: "identifier" } value && J.Is(value, "java.lang.Boolean") && J.TypeOf(value)?.Text == "Boolean" && !(J.Function(node) ?? node.Tree.Root).Descendants("binary_expression").Any(b => J.Op(b) is "==" or "!=" && J.IsNull(b.Field("right")) && b.Field("left")?.Text == value.Text))
        {
            return At(value, "This throws when it is null. Write Boolean.TRUE.equals(…).");
        }

        return null;
    }
}
