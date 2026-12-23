using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Inner (not static) classes with JUnit 5 tests but without <c>@Nested</c>: they do not run.
/// </summary>
[LydiusRule(
    "java/nested-test-class",
    FindingKind.Sast,
    "Inner test class without @Nested",
    Severity.Medium,
    "Inner (not static) classes with JUnit 5 tests but without @Nested: they do not run.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5790",
    Group = "Tests")]
public sealed class NestedTestClassRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent?.Kind == "class_body" && !J.Has(node, "static") && !J.Has(node, "abstract") && J.Annotation(node, "Nested") is null && J.Members(node).Any(m => m.Kind == "method_declaration" && J.IsTest(m)) && node.Tree.Text.Contains("org.junit.jupiter", StringComparison.Ordinal) && J.Superclass(node) is null ? At(node.Field("name")!, "JUnit does not run these tests. Add @Nested.") : null;
}
