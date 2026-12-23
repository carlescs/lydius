using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Classes named <c>…Test</c> or <c>…Tests</c> that extend nothing and have no test method.
/// </summary>
[LydiusRule(
    "java/test-class-without-tests",
    FindingKind.Sast,
    "Test class without tests",
    Severity.Medium,
    "Classes named …Test or …Tests that extend nothing and have no test method.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2187",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class TestClassWithoutTestsRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("name") is { } name && (name.Text.EndsWith("Test", StringComparison.Ordinal) || name.Text.EndsWith("Tests", StringComparison.Ordinal)) && node.Parent?.Kind == "program" && !J.Has(node, "abstract") && J.Superclass(node) is null && !J.Annotations(node).Any() && node.Tree.Text.Contains("junit", StringComparison.Ordinal) && !J.Interfaces(node).Any() && !node.Descendants("method_declaration").Any(m => J.Annotations(m).Any(a => J.AnnotationName(a) is not ("Before" or "BeforeEach" or "After" or "AfterEach" or "BeforeAll" or "AfterAll" or "BeforeClass" or "AfterClass" or "Override" or "SuppressWarnings"))) && !node.Descendants("class_declaration").Any()
            ? At(name, "The class has no @Test method, so nothing runs.") : null;
}
