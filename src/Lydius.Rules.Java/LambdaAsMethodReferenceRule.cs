using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>x -&gt; x.trim()</c> and <c>x -&gt; f(x)</c> where a method reference does.
/// </summary>
[LydiusRule(
    "java/lambda-as-method-reference",
    FindingKind.Sast,
    "Lambda that only calls a method",
    Severity.Info,
    "x -> x.trim() and x -> f(x) where a method reference does.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1612",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class LambdaAsMethodReferenceRule() : JavaNodeRule("lambda_expression")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("parameters") is { Kind: "identifier" } parameter && node.Field("body") is { Kind: "method_invocation" } call && (J.Args(call).Count == 0 && J.Receiver(call)?.Text == parameter.Text && J.TypeOf(parameter) is not null || J.Args(call) is [{ } only] && only.Text == parameter.Text && J.Receiver(call) is { Kind: "this" or "identifier" } receiver && receiver.Text != parameter.Text) ? At(node, "Write a method reference: A::b.") : null;
}
