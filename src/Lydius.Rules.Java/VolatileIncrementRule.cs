using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>count++</c> and <c>flag = !flag</c> on <c>volatile</c> fields: two threads can read the same value first.
/// </summary>
[LydiusRule(
    "java/volatile-increment",
    FindingKind.Sast,
    "Increment of a volatile field",
    Severity.High,
    "count++ and flag = !flag on volatile fields: two threads can read the same value first.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3078",
    Group = "Reliability")]
public sealed class VolatileIncrementRule() : JavaNodeRule("update_expression", "assignment_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (Changed(node) is { } name && J.VariableOf(name) is { IsField: true } field && J.Has(field.Declaration, "volatile") && !node.Ancestors().Any(a => a.Kind == "synchronized_statement") && !(J.Method(node) is { } method && J.Has(method, "synchronized")))
        {
            return At(node, "Two threads can read the same value and one change is lost. Use AtomicInteger, or a lock.");
        }

        return null;
    }

    /// <summary>What <c>++</c>, <c>+=</c> or <c>a = !a</c> reads and writes.</summary>
    private static JavaNode? Changed(JavaNode node)
    {
        if (node.Kind == "update_expression")
        {
            return node.NamedChildren.FirstOrDefault();
        }

        return J.Op(node) != "=" || node.Field("right") is { Kind: "unary_expression" } not && J.Same(not.Field("operand"), node.Field("left")) ? node.Field("left") : null;
    }
}
