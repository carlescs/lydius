using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>return null</c> in <c>toString()</c> or <c>clone()</c>.
/// </summary>
[LydiusRule(
    "java/null-from-tostring",
    FindingKind.Sast,
    "toString or clone that returns null",
    Severity.Medium,
    "return null in toString() or clone().",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-2225",
    Group = "Reliability")]
public sealed class NullFromTostringRule() : JavaNodeRule("return_statement")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.IsNull(node.NamedChildren.FirstOrDefault()) && J.Function(node) is { Kind: "method_declaration" } method && method.Field("name")?.Text is "toString" or "clone" && J.Parameters(method).Count == 0 ? At(node, "Callers do not expect null here. Return an empty text, or throw.") : null;
}
