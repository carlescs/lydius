using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>new Date(System.currentTimeMillis())</c> and <c>Instant.ofEpochMilli(System.currentTimeMillis())</c>, where
/// <c>new Date()</c> and <c>Instant.now()</c> say it.
/// </summary>
[LydiusRule(
    "java/roundabout-now",
    FindingKind.Sast,
    "Time of now taken in two steps",
    Severity.Info,
    "new Date(System.currentTimeMillis()) and Instant.ofEpochMilli(System.currentTimeMillis()), where new Date() and Instant.now() say it.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-8695",
    Group = "Dates",
    IsCodeSmell = true)]
public sealed class RoundaboutNowRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.IsStaticCall(node, "java.lang.System", "currentTimeMillis") && node.Parent is { Kind: "argument_list", Parent: { } outer } && J.Args(outer).Count == 1 && (J.IsNew(outer, "java.util.Date") || J.Name(outer) == "ofEpochMilli" && J.Receiver(outer)?.Text == "Instant"))
        {
            return At(outer, outer.Kind == "object_creation_expression" ? "Write new Date()." : "Write Instant.now().");
        }

        return null;
    }
}
