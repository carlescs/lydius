using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>text.toString()</c> and <c>"a" + String.valueOf(b)</c>.
/// </summary>
[LydiusRule(
    "java/redundant-tostring",
    FindingKind.Sast,
    "toString on a text",
    Severity.Info,
    "text.toString() and \"a\" + String.valueOf(b).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-1858",
    Group = "Maintainability",
    IsCodeSmell = true)]
public sealed class RedundantTostringRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Name(node) == "toString" && J.Args(node).Count == 0 && J.Receiver(node) is { } receiver && (receiver.Kind == "string_literal" || J.Is(receiver, "java.lang.String")) || J.IsStaticCall(node, "java.lang.String", "valueOf") && J.Args(node).Count == 1 && J.Outer(node) is { Kind: "binary_expression" } sum && J.Op(sum) == "+" && !node.Equals(sum.Field("left")) && J.IsString(sum.Field("left")) && !J.IsArray(J.Arg(node, 0)) ? At(node, "It is, or becomes, a text already.") : null;
}
