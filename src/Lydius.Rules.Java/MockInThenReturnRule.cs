using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>when(a.b()).thenReturn(mock(B.class))</c>: when the mock is itself stubbed there, Mockito throws
/// <c>UnfinishedStubbingException</c>.
/// </summary>
[LydiusRule(
    "java/mock-in-then-return",
    FindingKind.Sast,
    "Mock made inside thenReturn",
    Severity.Info,
    "when(a.b()).thenReturn(mock(B.class)): when the mock is itself stubbed there, Mockito throws UnfinishedStubbingException.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9016",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class MockInThenReturnRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "thenReturn" or "doReturn" && J.Args(node).FirstOrDefault(a => a.Kind == "method_invocation" && J.Name(a) == "mock") is { } mock ? At(mock, "Make the mock in a variable before the stubbing.") : null;
}
