using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Tests that wait a fixed time with <c>Thread.Sleep</c>: slow when it is long enough, and flaky when it is not.
/// </summary>
[LydiusRule(
    "csharp/sleep-in-test",
    FindingKind.Sast,
    "Thread.Sleep in a test",
    Severity.Low,
    "Tests that wait a fixed time with Thread.Sleep: slow when it is long enough, and flaky when it is not.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2925",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class SleepInTestRule : CSharpNodeRule<InvocationExpressionSyntax>
{
    protected override RuleMatch? Check(InvocationExpressionSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.CalledName(node) == "Sleep" && Facts.IsInTest(node) && CallTarget.Of(node, model, ct)?.ContainingType?.Is("System.Threading.Thread") == true
            ? At(node, "Wait for the condition the test needs, or control the time with a TimeProvider.")
            : null;
}
