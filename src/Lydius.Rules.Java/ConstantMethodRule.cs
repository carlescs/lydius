using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// Methods without parameters whose body is <c>return</c> with a number or text.
/// </summary>
[LydiusRule(
    "java/constant-method",
    FindingKind.Sast,
    "Method that returns a constant",
    Severity.Info,
    "Methods without parameters whose body is return with a number or text.",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-3400",
    Group = "Maintainability",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class ConstantMethodRule() : JavaNodeRule("method_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        J.Parameters(node).Count == 0 && node.Field("body") is { } body && J.Only(body) is { Kind: "return_statement" } only && J.IsLiteral(only.NamedChildren.FirstOrDefault()) && !J.IsNull(only.NamedChildren.First()) && !J.Annotations(node).Any() && J.Has(node, "private") ? At(node.Field("name")!, "Use a constant.") : null;
}
