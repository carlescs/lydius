using Lydius.Analyzers.Java.Rules;
using Lydius.Analyzers.Java.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.Java;

/// <summary>
/// <c>Order order = new Order()</c>, where <c>var</c> says it once (Java 10).
/// </summary>
[LydiusRule(
    "java/repeated-type",
    FindingKind.Sast,
    "Type written twice in a declaration",
    Severity.Info,
    "Order order = new Order(), where var says it once (Java 10).",
    HelpUri = "https://rules.sonarsource.com/java/RSPEC-6212",
    Group = "Modernization",
    IsCodeSmell = true,
    EnabledByDefault = false)]
public sealed class RepeatedTypeRule() : JavaNodeRule("local_variable_declaration")
{
    protected override JavaRuleMatch? Check(JavaNode node) =>
        node.Field("type") is { Kind: "type_identifier" } type && type.Text != "var" && node.NamedChildren.Where(c => c.Kind == "variable_declarator").ToList() is [{ } only] && only.Field("value") is { Kind: "object_creation_expression" } made && made.Field("type")?.Text == type.Text ? At(type, "Write var.") : null;
}
