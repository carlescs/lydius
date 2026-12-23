using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Several <c>@BeforeEach</c>, <c>@AfterEach</c>, <c>@BeforeAll</c> or <c>@AfterAll</c> methods in a class: their
/// order is not fixed.
/// </summary>
[LydiusRule(
    "java/lifecycle-method-twice",
    FindingKind.Sast,
    "Two setup methods of the same kind",
    Severity.Low,
    "Several @BeforeEach, @AfterEach, @BeforeAll or @AfterAll methods in a class: their order is not fixed.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-8745",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class LifecycleMethodTwiceRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Annotation(node, Names) is { } annotation && J.Members(J.Owner(node)).TakeWhile(m => !m.Equals(node)).Any(m => J.Annotation(m, J.AnnotationName(annotation)) is not null) ? At(annotation, "The order in which they run is not fixed. Join them.") : null;

    private static readonly string[] Names = ["BeforeEach", "AfterEach", "BeforeAll", "AfterAll", "Before", "After", "BeforeClass", "AfterClass"];
}
