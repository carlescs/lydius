using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Classes with JUnit 4 or 5 tests and <c>public void test…()</c> methods without <c>@Test</c>: they are not run.
/// </summary>
[LydiusRule(
    "java/test-without-annotation",
    FindingKind.Sast,
    "Test method that JUnit 3 would run",
    Severity.Medium,
    "Classes with JUnit 4 or 5 tests and public void test…() methods without @Test: they are not run.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9388",
    Group = "Tests")]
public sealed class TestWithoutAnnotationRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { } name && name.Text.StartsWith("test", StringComparison.Ordinal) && name.Text.Length > 4 && char.IsUpper(name.Text[4]) && J.Has(node, "public") && node.Field("type")?.Kind == "void_type" && !J.Annotations(node).Any() && J.Parameters(node).Count == 0 && J.Owner(node) is { } type && J.Superclass(type) is null && J.Members(type).Any(J.IsTest) && J.Count(node.Tree, name.Text) == 1 ? At(name, "Without @Test this is not run.") : null;
}
