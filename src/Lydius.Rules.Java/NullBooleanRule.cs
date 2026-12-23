using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>return null</c> where callers write <c>if (f())</c>.
/// </summary>
[LydiusRule(
    "java/null-boolean",
    FindingKind.Sast,
    "null returned from a Boolean method",
    Severity.Low,
    "return null where callers write if (f()).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2447",
    Group = "Reliability",
    IsCodeSmell = true)]
public sealed class NullBooleanRule() : JavaNodeRule("return_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsNull(node.NamedChildren.FirstOrDefault()) && J.Function(node) is { Kind: "method_declaration" } method && node.Tree.IsType(method.Field("type"), "java.lang.Boolean") && J.Annotation(method, "Nullable", "CheckForNull") is null ? At(node, "if (f()) throws then. Return a boolean, or an Optional or enum.") : null;
}
