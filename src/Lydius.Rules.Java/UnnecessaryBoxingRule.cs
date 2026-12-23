using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Integer.valueOf(x).intValue()</c>, <c>new Integer(3).intValue()</c> and <c>Integer.valueOf(…)</c> given to an
/// <c>int</c>.
/// </summary>
[LydiusRule(
    "java/unnecessary-boxing",
    FindingKind.Sast,
    "Value boxed or unboxed for nothing",
    Severity.Info,
    "Integer.valueOf(x).intValue(), new Integer(3).intValue() and Integer.valueOf(…) given to an int.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2153",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class UnnecessaryBoxingRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) is "intValue" or "longValue" or "doubleValue" or "floatValue" or "booleanValue" && J.Receiver(node) is { } boxed && (boxed.Kind == "object_creation_expression" || J.Name(boxed) == "valueOf" && J.Receiver(boxed)?.Text is "Integer" or "Long" or "Double" or "Float" or "Boolean" && !J.IsString(J.Arg(boxed, 0))) ? At(node, "The value goes into an object and out again. Use it, or parse it, directly.") : null;
}
