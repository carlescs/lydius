using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>if (a instanceof B) { B b = (B) a; }</c>, which <c>a instanceof B b</c> does.
/// </summary>
[LydiusRule(
    "java/pattern-matching-instanceof",
    FindingKind.Sast,
    "instanceof followed by a cast",
    Severity.Info,
    "if (a instanceof B) { B b = (B) a; }, which a instanceof B b does.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6201",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class PatternMatchingInstanceofRule() : JavaNodeRule("if_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Inner(node.Field("condition")!) is { Kind: "instanceof_expression" } test && test.Field("name") is null && test.Field("right") is { } type && node.Field("consequence")!.Descendants("cast_expression").Any(c => J.Same(c.Field("type"), type) && J.Same(c.Field("value"), test.Field("left"))) ? At(test, "Since Java 16 this can declare the variable: a instanceof B b.") : null;
}
