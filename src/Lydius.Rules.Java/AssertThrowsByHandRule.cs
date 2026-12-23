using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>try { …; fail(); } catch</c>, <c>@Test(expected = …)</c> and <c>ExpectedException</c>: <c>assertThrows</c> also
/// says which call threw.
/// </summary>
[LydiusRule(
    "java/assert-throws-by-hand",
    FindingKind.Sast,
    "Exception tested by hand",
    Severity.Low,
    "try { …; fail(); } catch, @Test(expected = …) and ExpectedException: assertThrows also says which call threw.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-8714",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class AssertThrowsByHandRule() : JavaNodeRule("try_statement", "annotation", "field_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (node.Kind == "annotation")
        {
            return J.AnnotationName(node) == "Test" && J.Element(node, "expected") is not null ? At(node, "Any line of the test may throw it. Use assertThrows around the call.") : null;
        }

        if (node.Kind == "field_declaration")
        {
            return J.Simple(node.Field("type")) == "ExpectedException" && J.Annotation(node, "Rule") is not null ? At(node, "Any later line of the test may throw it. Use assertThrows around the call.") : null;
        }

        return J.IsInTest(node) && J.Statements(node.Field("body")).LastOrDefault() is { } last && J.Expression(last) is { } call && J.IsAssertion(call, "fail") && node.NamedChildren.Any(c => c.Kind == "catch_clause") ? At(node, "Use assertThrows around the call.") : null;
    }
}
