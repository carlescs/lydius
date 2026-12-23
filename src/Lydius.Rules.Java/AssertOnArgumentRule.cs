using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>assert a != null</c> for a parameter of a public method: without <c>-ea</c> it does nothing.
/// </summary>
[LydiusRule(
    "java/assert-on-argument",
    FindingKind.Sast,
    "assert on an argument of a public method",
    Severity.Low,
    "assert a != null for a parameter of a public method: without -ea it does nothing.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-4274",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class AssertOnArgumentRule() : JavaNodeRule("assert_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Method(node) is { } method && J.Has(method, "public") && J.Owner(method)?.Kind == "class_declaration" && node.Parent?.Parent?.Equals(method) == true && node.NamedChildren.FirstOrDefault() is { } condition && condition.Descendants("identifier").FirstOrDefault() is { } name && J.Parameters(method).Exists(p => J.ParameterName(p) == name.Text) && !J.IsTest(method) ? At(node, "Without -ea callers can pass anything. Throw an IllegalArgumentException.") : null;
}
