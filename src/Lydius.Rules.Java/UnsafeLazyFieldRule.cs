using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>if (instance == null) { instance = new A(); }</c> for a static field in a method that is not
/// <c>synchronized</c>.
/// </summary>
[LydiusRule(
    "java/unsafe-lazy-field",
    FindingKind.Sast,
    "Static field created on first use without a lock",
    Severity.Medium,
    "if (instance == null) { instance = new A(); } for a static field in a method that is not synchronized.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2444",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class UnsafeLazyFieldRule() : JavaNodeRule("if_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Inner(node.Field("condition")!) is { Kind: "binary_expression" } test && J.Op(test) == "==" && J.IsNull(test.Field("right")) && test.Field("left") is { } name && J.VariableOf(name) is { IsField: true } field && J.Has(field.Declaration, "static") && !J.Has(field.Declaration, "volatile") && J.Statements(node.Field("consequence")).Exists(s => J.Expression(s) is { Kind: "assignment_expression" } a && a.Field("left")?.Text == name.Text) && J.Method(node) is { } method && !J.Has(method, "synchronized") && !node.Ancestors().Any(a => a.Kind == "synchronized_statement") && field.Type?.Kind is not "integral_type" && !J.HasTests(node.Tree)
            ? At(node, "Two threads can each create one, or see a half-made one. Use a holder class, or synchronized.") : null;
}
