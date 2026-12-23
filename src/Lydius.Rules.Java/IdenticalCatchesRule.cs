using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>catch</c> clauses of a <c>try</c> with the same body, of a statement or more.
/// </summary>
[LydiusRule(
    "java/identical-catches",
    FindingKind.Sast,
    "Two catches that do the same",
    Severity.Low,
    "catch clauses of a try with the same body, of a statement or more.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2147",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class IdenticalCatchesRule() : JavaNodeRule("catch_clause")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("body") is { } body && J.Statements(body).Count > 0 && node.Parent!.NamedChildren.TakeWhile(c => !c.Equals(node)).LastOrDefault(c => c.Kind == "catch_clause") is { } before && J.Same(before.Field("body"), body) && Name(before) == Name(node) && !J.Caught(node).Any(t => J.Simple(t) is "Exception" or "Throwable") ? At(node, "Join them: catch (A | B e).") : null;

    private static string? Name(JavaNode clause) => clause.NamedChildren.First(c => c.Kind == "catch_formal_parameter").Field("name")?.Text;
}
