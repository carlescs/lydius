using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@Test</c> together with <c>@ParameterizedTest</c>, <c>@RepeatedTest</c> or <c>@TestFactory</c>: the test runs
/// twice, or fails.
/// </summary>
[LydiusRule(
    "java/competing-test-annotations",
    FindingKind.Sast,
    "Two test annotations",
    Severity.High,
    "@Test together with @ParameterizedTest, @RepeatedTest or @TestFactory: the test runs twice, or fails.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5967",
    Group = "Tests")]
public sealed class CompetingTestAnnotationsRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotations(node).Count(a => J.AnnotationName(a) is "Test" or "ParameterizedTest" or "RepeatedTest" or "TestFactory" or "TestTemplate") > 1 ? At(node.Field("name")!, "Each of them runs the method. Keep one.") : null;
}
