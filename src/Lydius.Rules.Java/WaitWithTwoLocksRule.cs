using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>wait</c> gives back one lock and keeps the other: who should wake it up may wait for that one.
/// </summary>
[LydiusRule(
    "java/wait-with-two-locks",
    FindingKind.Sast,
    "wait while holding two locks",
    Severity.Medium,
    "wait gives back one lock and keeps the other: who should wake it up may wait for that one.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3046",
    Group = "Concurrency")]
public sealed class WaitWithTwoLocksRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node)
    {
        if (J.Name(node) == "wait" && J.Args(node).Count < 3 && node.Ancestors().TakeWhile(a => a.Kind is not ("method_declaration" or "lambda_expression" or "class_body")).Count(a => a.Kind == "synchronized_statement") is var blocks && blocks + (J.Method(node) is { } method && J.Has(method, "synchronized") ? 1 : 0) > 1)
        {
            return At(node, "It gives back one lock and keeps the other. Hold only the one it waits on.");
        }

        return null;
    }
}
