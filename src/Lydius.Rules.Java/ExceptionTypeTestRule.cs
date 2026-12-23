using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>if (e instanceof X)</c> in a <c>catch</c>, which another <c>catch</c> does.
/// </summary>
[LydiusRule(
    "java/exception-type-test",
    FindingKind.Sast,
    "Type of an exception tested in catch",
    Severity.Low,
    "if (e instanceof X) in a catch, which another catch does.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1193",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class ExceptionTypeTestRule() : JavaNodeRule("if_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent?.Parent is { Kind: "catch_clause" } clause && J.Inner(node.Field("condition")!) is { Kind: "instanceof_expression" } test && test.Field("left")?.Text == clause.NamedChildren.First(c => c.Kind == "catch_formal_parameter").Field("name")?.Text ? At(test, "Write a catch for this type.") : null;
}
