using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Thread.sleep</c> in a test: too short on a busy machine, too long on others.
/// </summary>
[LydiusRule(
    "java/sleep-in-test",
    FindingKind.Sast,
    "Sleep in a test",
    Severity.Low,
    "Thread.sleep in a test: too short on a busy machine, too long on others.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2925",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class SleepInTestRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsStaticCall(node, "java.lang.Thread", "sleep") && J.IsInTest(node) ? At(node, "It is too short on a busy machine and too long on others. Wait for the condition (Awaitility).") : null;
}
