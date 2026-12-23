using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Arrays.asList(array).stream()</c>, which <c>Arrays.stream(array)</c> does.
/// </summary>
[LydiusRule(
    "java/boxed-array-stream",
    FindingKind.Sast,
    "Boxed stream of an array",
    Severity.Info,
    "Arrays.asList(array).stream(), which Arrays.stream(array) does.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3631",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class BoxedArrayStreamRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "stream" && J.Args(node).Count == 0 && J.Receiver(node) is { } list && J.IsStaticCall(list, "java.util.Arrays", "asList") && J.Args(list) is [{ } only] && J.IsArray(only) ? At(node, "Use Arrays.stream.") : null;
}
