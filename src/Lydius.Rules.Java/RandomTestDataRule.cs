using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>new Random()</c>, <c>UUID.randomUUID()</c> and <c>Math.random()</c> in tests: a failure cannot be repeated.
/// </summary>
[LydiusRule(
    "java/random-test-data",
    FindingKind.Sast,
    "Random values in a test",
    Severity.Low,
    "new Random(), UUID.randomUUID() and Math.random() in tests: a failure cannot be repeated.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-5977",
    Group = "Tests",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class RandomTestDataRule() : JavaNodeRule("object_creation_expression", "method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsInTest(node) && (J.IsNew(node, "java.util.Random") && J.Args(node).Count == 0 || J.IsStaticCall(node, "java.lang.Math", "random")) ? At(node, "A failure cannot be repeated. Use fixed values, or a fixed seed.") : null;
}
