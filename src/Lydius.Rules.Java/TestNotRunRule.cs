using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>private</c>, <c>static</c> or non-void <c>@Test</c> methods, which JUnit 5 skips without a failure.
/// </summary>
[LydiusRule(
    "java/test-not-run",
    FindingKind.Sast,
    "JUnit 5 test that is not run",
    Severity.High,
    "private, static or non-void @Test methods, which JUnit 5 skips without a failure.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5810",
    Group = "Tests")]
public sealed class TestNotRunRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, "Test", "ParameterizedTest", "RepeatedTest") is not null && node.Tree.Text.Contains("org.junit.jupiter", StringComparison.Ordinal) && (J.Has(node, "private") || J.Has(node, "static") || node.Field("type")?.Kind != "void_type") ? At(node.Field("name")!, "JUnit skips this. Make it a void method that is neither private nor static.") : null;
}
