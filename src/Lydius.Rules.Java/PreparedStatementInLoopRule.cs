using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>prepareStatement</c> with constant SQL in a loop.
/// </summary>
[LydiusRule(
    "java/prepared-statement-in-loop",
    FindingKind.Sast,
    "Statement prepared again and again",
    Severity.Low,
    "prepareStatement with constant SQL in a loop.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-9142",
    Group = "Performance",
    IsCodeSmell = true)]
public sealed class PreparedStatementInLoopRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "prepareStatement" && J.Arg(node, 0) is { Kind: "string_literal" } && node.Ancestors().TakeWhile(a => a.Kind is not ("method_declaration" or "lambda_expression" or "class_body")).Any(J.IsLoop) ? At(node, "Prepare it once before the loop, and use addBatch.") : null;
}
