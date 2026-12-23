using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>text.contains(text)</c>, <c>text.replace("a", "a")</c>, <c>text.substring(0)</c>.
/// </summary>
[LydiusRule(
    "java/pointless-string-operation",
    FindingKind.Sast,
    "Text operation whose result is known",
    Severity.Low,
    "text.contains(text), text.replace(\"a\", \"a\"), text.substring(0).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2121",
    Group = "Reliability")]
public sealed class PointlessStringOperationRule() : JavaNodeRule("method_invocation")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsString(J.Receiver(node)) && (J.Name(node) is "contains" or "startsWith" or "endsWith" or "indexOf" or "compareTo" or "equalsIgnoreCase" && J.Args(node) is [{ } only] && J.Same(only, J.Receiver(node)) || J.Name(node) is "replace" or "replaceAll" or "replaceFirst" && J.Args(node) is [{ } from, { } to] && J.Same(from, to) || J.Name(node) == "substring" && J.Args(node) is [{ Text: "0" }]) ? At(node, "The result is always the same. One of the arguments is a mistake.") : null;
}
