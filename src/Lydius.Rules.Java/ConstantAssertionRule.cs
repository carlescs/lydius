using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>assertTrue(true)</c>, <c>assertEquals(true, x)</c>, <c>assertEquals(null, x)</c>.
/// </summary>
[LydiusRule(
    "java/constant-assertion",
    FindingKind.Sast,
    "Assertion on a constant",
    Severity.Low,
    "assertTrue(true), assertEquals(true, x), assertEquals(null, x).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2701",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class ConstantAssertionRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsAssertion(node, "assertTrue", "assertFalse", "assertNull", "assertNotNull") && J.IsLiteral(J.Arg(node, 0)) && !(J.Args(node).Count > 1 && J.Arg(node, 0)!.Kind == "string_literal") && !node.Ancestors().Any(a => a.Kind == "catch_clause") || J.IsAssertion(node, "assertEquals", "assertNotEquals", "assertSame") && J.Args(node).Count == 2 && J.Args(node).Any(a => a.Kind is "true" or "false" or "null_literal") ? At(node, "Use assertTrue, assertFalse or assertNull, or test a value.") : null;
}
