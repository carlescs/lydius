using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>@Mock</c> fields in a class without <c>@ExtendWith</c>, <c>@RunWith</c>, a rule or <c>openMocks</c>: they are
/// <c>null</c>.
/// </summary>
[LydiusRule(
    "java/mocks-not-initialized",
    FindingKind.Sast,
    "Mocks that nobody creates",
    Severity.Medium,
    "@Mock fields in a class without @ExtendWith, @RunWith, a rule or openMocks: they are null.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5979",
    Group = "Tests")]
public sealed class MocksNotInitializedRule() : JavaNodeRule("class_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Parent?.Kind == "program" && J.Superclass(node) is null && J.Members(node).FirstOrDefault(m => m.Kind == "field_declaration" && J.Annotation(m, "Mock", "InjectMocks", "Spy", "Captor") is not null) is { } mock && J.Members(node).Any(J.IsTest) && !J.Annotations(node).Any(a => J.AnnotationName(a) is not ("DisplayName" or "SuppressWarnings" or "Tag")) && !node.Text.Contains("Mocks(", StringComparison.Ordinal) && !node.Text.Contains("MockitoRule", StringComparison.Ordinal) && !node.Text.Contains("MockitoSession", StringComparison.Ordinal) && !node.Text.Contains("MockitoJUnit", StringComparison.Ordinal) ? At(mock, "Nobody creates this mock, so it is null. Add @ExtendWith(MockitoExtension.class).") : null;
}
