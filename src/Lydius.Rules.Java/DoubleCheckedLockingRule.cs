using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// A field tested before and inside <c>synchronized</c> that is not <c>volatile</c>: another thread can see a
/// half-made object.
/// </summary>
[LydiusRule(
    "java/double-checked-locking",
    FindingKind.Sast,
    "Double-checked locking without volatile",
    Severity.High,
    "A field tested before and inside synchronized that is not volatile: another thread can see a half-made object.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2168",
    Group = "Reliability")]
public sealed class DoubleCheckedLockingRule() : JavaNodeRule("synchronized_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("body") is { } body && J.Statements(body).Find(s => s.Kind == "if_statement") is { } inner && NullChecked(inner) is { } name && node.Ancestors().TakeWhile(a => a.Kind is "block" or "if_statement").Any(a => a.Kind == "if_statement" && NullChecked(a)?.Text == name.Text) && J.VariableOf(name) is { IsField: true } field && !J.Has(field.Declaration, "volatile") && field.Type?.Kind is not ("integral_type" or "boolean_type")
            ? At(node, $"Another thread can see {name.Text} before it is complete. Make the field volatile, or use a holder class.") : null;

    private static JavaNode? NullChecked(JavaNode statement) => statement.Field("condition") is { } condition && J.Inner(condition) is { Kind: "binary_expression" } check && J.Op(check) == "==" && J.IsNull(check.Field("right")) ? check.Field("left") : null;
}
